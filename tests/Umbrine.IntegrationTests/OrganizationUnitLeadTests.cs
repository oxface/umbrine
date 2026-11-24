using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OrganizationUnitLeadTests(FoundationFixture fixture)
{
    [Fact]
    public async Task UnitLeads_ScheduleHandoverAndCancel_PreservesOneLeadAndHistory()
    {
        var token = TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organizations = global.GetRequiredService<IOrganizationAccess>();
        var organization = await organizations.CreateAsync("Lead schedule", token);
        var other = await organizations.CreateAsync("Another lead schedule", token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await using var outside = fixture.Services(owner.Id, other.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(
            owner.Id,
            new(OrganizationStructurePermissions.Manage, true, 0),
            token
        );
        await grants.ChangeAsync(owner.Id, new(PersonnelPermissions.Manage, true, 0), token);
        await outside
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(PersonnelPermissions.Manage, true, 0), token);

        var people = scope.GetRequiredService<IPeople>();
        var riley = await RecordAsync(people, "Riley Morgan");
        var casey = await RecordAsync(people, "Casey Lee");
        var draft = await people.CreateAsync(new("Draft only", null), token);
        var outsider = await RecordAsync(outside.GetRequiredService<IPeople>(), "Outside");
        var structure = scope.GetRequiredService<IOrganizationStructure>();
        var first = await structure.CreateAsync(
            new(StructureDefinitionKind.Department, "Engineering", null, 0),
            token
        );
        var unit = Assert.Single(first.Definitions);
        var today = first.Today;
        var handover = today.AddDays(10);

        using var client = fixture.Client(subject);
        var session = await client.GetFromJsonAsync<Session>("/api/session", token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        var root = $"/api/organizations/{organization.Slug}";
        var candidates = $"{root}/structure/unit-lead-candidates";
        var assignments = $"{root}/structure/definitions/{unit.Id}/unit-leads";
        using var denied = await client.GetAsync(candidates, token);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var deniedWrite = await client.PostAsJsonAsync(
            assignments,
            new ScheduleUnitLead(riley.Id, null, today, null, first.Version),
            token
        );
        Assert.Equal(HttpStatusCode.Forbidden, deniedWrite.StatusCode);
        await grants.ChangeAsync(
            owner.Id,
            new(OrganizationStructurePermissions.AssignUnitLeads, true, 0),
            token
        );

        var eligible = await client.GetFromJsonAsync<UnitLeadCandidate[]>(candidates, token);
        Assert.Equal(new[] { casey.Id, riley.Id }, eligible!.Select(item => item.Id));
        foreach (var personId in new[] { draft.Id, outsider.Id })
        {
            using var invalidPerson = await client.PostAsJsonAsync(
                assignments,
                new ScheduleUnitLead(personId, null, today, null, first.Version),
                token
            );
            Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidPerson.StatusCode);
        }

        using var invalidDate = await client.PostAsJsonAsync(
            assignments,
            new ScheduleUnitLead(riley.Id, null, today.AddDays(-1), null, first.Version),
            token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalidDate.StatusCode);
        var initial = await ReadAsync(
            await client.PostAsJsonAsync(
                assignments,
                new ScheduleUnitLead(riley.Id, "Department Manager", today, null, first.Version),
                token
            )
        );
        var incumbent = Assert.Single(initial.UnitLeads);
        var scheduled = await ReadAsync(
            await client.PostAsJsonAsync(
                assignments,
                new ScheduleUnitLead(
                    casey.Id,
                    "Head of Engineering",
                    handover,
                    null,
                    initial.Version
                ),
                token
            )
        );
        var successor = Assert.Single(scheduled.UnitLeads, lead => lead.PersonId == casey.Id);
        Assert.Equal(handover, successor.StartsOn);
        Assert.Equal(
            handover.AddDays(-1),
            Assert.Single(scheduled.UnitLeads, lead => lead.Id == incumbent.Id).EndsOn
        );

        using var overlap = await client.PostAsJsonAsync(
            assignments,
            new ScheduleUnitLead(riley.Id, null, handover.AddDays(-2), null, scheduled.Version),
            token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, overlap.StatusCode);
        var blocked = await Assert.ThrowsAsync<AccessValidationException>(() =>
            structure.ArchiveAsync(unit.Id, new(scheduled.Version), token)
        );
        Assert.Equal("organization.structure.has-unit-leads", blocked.Code);

        var cancelled = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{assignments}/{successor.Id}/cancel",
                new CancelScheduledUnitLead(scheduled.Version),
                token
            )
        );
        Assert.NotNull(
            Assert.Single(cancelled.UnitLeads, lead => lead.Id == successor.Id).CancelledAt
        );
        Assert.Null(Assert.Single(cancelled.UnitLeads, lead => lead.Id == incumbent.Id).EndsOn);
        var ended = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{assignments}/{incumbent.Id}/end",
                new EndUnitLead(today, cancelled.Version),
                token
            )
        );
        Assert.Equal(today, Assert.Single(ended.UnitLeads, lead => lead.Id == incumbent.Id).EndsOn);

        var history = await client.GetFromJsonAsync<OrganizationHistoryEntry[]>(
            $"{root}/history",
            token
        );
        var log = history!
            .Select(entry => entry.Details)
            .OfType<OrganizationUnitLeadChangedV1>()
            .ToArray();
        Assert.Equal(4, log.Length);
        var change = Assert.Single(log, item => item.After.CancelledAt is not null);
        Assert.Equal(handover.AddDays(-1), change.RelatedBefore!.EndsOn);
        Assert.Null(change.RelatedAfter!.EndsOn);

        async Task<PersonDetail> RecordAsync(IPeople directory, string name)
        {
            var profile = await directory.CreateAsync(new(name, null), token);
            return await directory.ApplyAsync(profile.Slug, profile.Version, token);
        }

        async Task<OrganizationStructureWorkspace> ReadAsync(HttpResponseMessage response)
        {
            using (response)
            {
                Assert.True(
                    response.IsSuccessStatusCode,
                    await response.Content.ReadAsStringAsync(token)
                );
                return (
                    await response.Content.ReadFromJsonAsync<OrganizationStructureWorkspace>(token)
                )!;
            }
        }
    }

    private sealed record Session(string CsrfToken);
}
