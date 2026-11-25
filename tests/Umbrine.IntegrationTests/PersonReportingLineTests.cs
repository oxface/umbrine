using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonReportingLineTests(FoundationFixture fixture)
{
    [Fact]
    public async Task ReportingLines_HandoverAndCancellation_PreserveDatesHistoryAndAuthority()
    {
        var token = TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var actor = await fixture.Account(subject);
        await using var global = fixture.Services(actor.Id, null);
        var organizations = global.GetRequiredService<IOrganizationAccess>();
        var organization = await organizations.CreateAsync("Arbor reporting lines", token);
        var otherOrganization = await organizations.CreateAsync("Aspen reporting lines", token);
        await using var scope = fixture.Services(actor.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(actor.Id, new(PersonnelPermissions.Manage, true, 0), token);
        var people = scope.GetRequiredService<IPeople>();
        var riley = await CreatePersonAsync(people, "Riley Morgan", token);
        var jordan = await CreatePersonAsync(people, "Jordan Vale", token);
        var taylor = await CreatePersonAsync(people, "Taylor Lane", token);
        var draft = await people.CreateAsync(new("Unapplied", null), token);

        await using var otherScope = fixture.Services(actor.Id, otherOrganization.Id);
        await otherScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(actor.Id, new(PersonnelPermissions.Manage, true, 0), token);
        var foreign = await CreatePersonAsync(
            otherScope.GetRequiredService<IPeople>(),
            "Foreign manager",
            token
        );

        using var client = await OpenClientAsync(subject, token);
        var root = $"/api/organizations/{organization.Slug}/personnel/people";
        var path = $"{root}/{riley.Slug}/reporting-lines";
        var initial = await ReadAsync(await client.GetAsync(path, token), token);
        Assert.Empty(initial.EligibleManagers);
        var first = new RecordPersonReportingLine(jordan.Id, initial.Today.AddDays(-20), null, 0);
        using var denied = await client.PostAsJsonAsync(path, first, token);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        await grants.ChangeAsync(
            actor.Id,
            new(PersonnelPermissions.ManageReportingLines, true, 0),
            token
        );

        var available = await ReadAsync(await client.GetAsync(path, token), token);
        Assert.Equal(
            [jordan.Id, taylor.Id],
            available.EligibleManagers.Select(manager => manager.Id)
        );
        foreach (var invalidManager in new[] { riley.Id, draft.Id, foreign.Id })
        {
            using var invalid = await client.PostAsJsonAsync(
                path,
                first with
                {
                    ManagerId = invalidManager,
                },
                token
            );
            Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        }

        using var draftReport = await client.PostAsJsonAsync(
            $"{root}/{draft.Slug}/reporting-lines",
            first,
            token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, draftReport.StatusCode);
        var initialLine = await ReadAsync(await client.PostAsJsonAsync(path, first, token), token);
        var original = Assert.Single(initialLine.Periods);
        var jordanPath = $"{root}/{jordan.Slug}/reporting-lines";
        var directReports = await ReadAsync(await client.GetAsync(jordanPath, token), token);
        Assert.Equal(riley.Id, Assert.Single(directReports.DirectReports).Id);

        var next = new RecordPersonReportingLine(
            taylor.Id,
            initial.Today.AddDays(10),
            null,
            initialLine.Version
        );
        using var stale = await client.PostAsJsonAsync(
            path,
            next with
            {
                ExpectedVersion = 0,
            },
            token
        );
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var planned = await ReadAsync(await client.PostAsJsonAsync(path, next, token), token);
        var successor = Assert.Single(planned.Periods, line => line.Manager.Id == taylor.Id);
        Assert.Equal(
            next.StartsOn.AddDays(-1),
            Assert.Single(planned.Periods, line => line.Id == original.Id).EndsOn
        );
        var cancelled = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{path}/{successor.Id}/cancel",
                new CancelPersonReportingLine(planned.Version),
                token
            ),
            token
        );
        Assert.NotNull(
            Assert.Single(cancelled.Periods, line => line.Id == successor.Id).CancelledAt
        );
        Assert.Null(Assert.Single(cancelled.Periods, line => line.Id == original.Id).EndsOn);

        var replanned = await ReadAsync(
            await client.PostAsJsonAsync(
                path,
                next with
                {
                    ExpectedVersion = cancelled.Version,
                },
                token
            ),
            token
        );
        var newSuccessor = Assert.Single(
            replanned.Periods,
            line => line.Manager.Id == taylor.Id && line.CancelledAt is null
        );
        // This relationship starts after the handover and makes restoration of the previous manager unsafe.
        await ReadAsync(
            await client.PostAsJsonAsync(
                jordanPath,
                new RecordPersonReportingLine(riley.Id, next.StartsOn, null, 0),
                token
            ),
            token
        );
        var safeCancellation = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{path}/{newSuccessor.Id}/cancel",
                new CancelPersonReportingLine(replanned.Version),
                token
            ),
            token
        );
        Assert.NotNull(
            Assert.Single(safeCancellation.Periods, line => line.Id == newSuccessor.Id).CancelledAt
        );
        Assert.Equal(
            next.StartsOn.AddDays(-1),
            Assert.Single(safeCancellation.Periods, line => line.Id == original.Id).EndsOn
        );

        var ended = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{path}/{original.Id}/end",
                new EndPersonReportingLine(initial.Today, safeCancellation.Version),
                token
            ),
            token
        );
        Assert.Equal(
            initial.Today,
            Assert.Single(ended.Periods, line => line.Id == original.Id).EndsOn
        );
        var history = await client.GetFromJsonAsync<PersonHistoryEntry[]>(
            $"{root}/{riley.Slug}/history",
            token
        );
        Assert.Contains(
            history!,
            entry =>
                entry.ActorId == actor.Id.ToString("D")
                && entry.Details is PersonReportingLineChangedV1 change
                && change.After.Manager.Id == taylor.Id
                && change.RelatedBefore?.Manager.Id == jordan.Id
                && change.RelatedAfter?.EndsOn == next.StartsOn.AddDays(-1)
        );
        Assert.Contains(
            history!,
            entry =>
                entry.Details is PersonReportingLineChangedV1 change
                && change.After.Id == successor.Id
                && change.After.CancelledAt is not null
                && change.RelatedBefore?.EndsOn is not null
                && change.RelatedAfter is { EndsOn: null }
        );
    }

    [Fact]
    public async Task ReportingLines_ConcurrentOrIndirectCycles_RejectSharedEffectiveDays()
    {
        var token = TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var actor = await fixture.Account(subject);
        await using var global = fixture.Services(actor.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Cedar reporting lines", token);
        await using var scope = fixture.Services(actor.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(actor.Id, new(PersonnelPermissions.Manage, true, 0), token);
        await grants.ChangeAsync(
            actor.Id,
            new(PersonnelPermissions.ManageReportingLines, true, 0),
            token
        );
        var people = scope.GetRequiredService<IPeople>();
        var riley = await CreatePersonAsync(people, "Riley", token);
        var jordan = await CreatePersonAsync(people, "Jordan", token);
        var taylor = await CreatePersonAsync(people, "Taylor", token);
        var casey = await CreatePersonAsync(people, "Casey", token);
        var blair = await CreatePersonAsync(people, "Blair", token);
        using var client = await OpenClientAsync(subject, token);
        var start = (
            await ReadAsync(await client.GetAsync(Path(riley), token), token)
        ).Today.AddDays(15);

        await ReadAsync(await RecordAsync(jordan, taylor, start, start.AddDays(1)), token);
        await ReadAsync(
            await RecordAsync(taylor, riley, start.AddDays(1), start.AddDays(2)),
            token
        );
        using var cycle = await RecordAsync(riley, jordan, start, start.AddDays(1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cycle.StatusCode);
        Assert.Contains(
            "personnel.reporting-line.cycle",
            await cycle.Content.ReadAsStringAsync(token),
            StringComparison.Ordinal
        );
        await ReadAsync(await RecordAsync(riley, jordan, start.AddDays(2), null), token);

        var race = await Task.WhenAll(
            RecordAsync(casey, blair, start, null),
            RecordAsync(blair, casey, start, null)
        );
        using var first = race[0];
        using var second = race[1];
        Assert.Single(race, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(race, response => response.StatusCode == HttpStatusCode.UnprocessableEntity);

        string Path(PersonDetail person) =>
            $"/api/organizations/{organization.Slug}/personnel/people/{person.Slug}/reporting-lines";
        Task<HttpResponseMessage> RecordAsync(
            PersonDetail person,
            PersonDetail manager,
            DateOnly from,
            DateOnly? to
        ) =>
            client.PostAsJsonAsync(
                Path(person),
                new RecordPersonReportingLine(manager.Id, from, to, 0),
                token
            );
    }

    private static async Task<PersonDetail> CreatePersonAsync(
        IPeople people,
        string name,
        CancellationToken token
    )
    {
        var draft = await people.CreateAsync(new(name, null), token);
        return await people.ApplyAsync(draft.Slug, draft.Version, token);
    }

    private async Task<HttpClient> OpenClientAsync(string subject, CancellationToken token)
    {
        var client = fixture.Client(subject);
        var session = await client.GetFromJsonAsync<Session>("/api/session", token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        return client;
    }

    private static async Task<PersonReportingLineWorkspace> ReadAsync(
        HttpResponseMessage response,
        CancellationToken token
    )
    {
        using (response)
        {
            Assert.True(
                response.IsSuccessStatusCode,
                await response.Content.ReadAsStringAsync(token)
            );
            return (await response.Content.ReadFromJsonAsync<PersonReportingLineWorkspace>(token))!;
        }
    }

    private sealed record Session(string CsrfToken);
}
