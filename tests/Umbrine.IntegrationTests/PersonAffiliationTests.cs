using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class PersonAffiliationTests(FoundationFixture fixture)
{
    [Fact]
    public async Task Affiliations_TransferAndRetire_PreserveHistoryAndPreventConcurrentArchivedReferences()
    {
        var token = TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organizations = global.GetRequiredService<IOrganizationAccess>();
        var organization = await organizations.CreateAsync("Affiliation Aster", token);
        var other = await organizations.CreateAsync("Affiliation Birch", token);

        await using var scope = fixture.Services(owner.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                OrganizationStructurePermissions.Manage,
            }
        )
            await grants.ChangeAsync(owner.Id, new(permission, true, 0), token);

        var people = scope.GetRequiredService<IPeople>();
        var draft = await people.CreateAsync(new("Riley Morgan", null), token);
        var person = await people.ApplyAsync(draft.Slug, draft.Version, token);
        var unpublished = await people.CreateAsync(new("Profile still in draft", null), token);
        var structure = scope.GetRequiredService<IOrganizationStructure>();
        var initial = await structure.CreateAsync(
            new(StructureDefinitionKind.Department, "Delivery", null, 0),
            token
        );
        var delivery = Assert.Single(initial.Definitions);
        var second = await structure.CreateAsync(
            new(StructureDefinitionKind.BusinessUnit, "Platform", null, initial.Version),
            token
        );
        var platform = Assert.Single(second.Definitions, item => item.Name == "Platform");
        var third = await structure.CreateAsync(
            new(StructureDefinitionKind.Location, "North office", null, second.Version),
            token
        );
        var north = Assert.Single(third.Definitions, item => item.Name == "North office");
        var today = third.Today;

        await using var otherScope = fixture.Services(owner.Id, other.Id);
        await otherScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(OrganizationStructurePermissions.Manage, true, 0), token);
        var foreign = Assert.Single(
            (
                await otherScope
                    .GetRequiredService<IOrganizationStructure>()
                    .CreateAsync(
                        new(StructureDefinitionKind.Department, "Foreign unit", null, 0),
                        token
                    )
            ).Definitions
        );

        using var client = fixture.Client(subject);
        var session = await client.GetFromJsonAsync<Session>("/api/session", token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        var root = $"/api/organizations/{organization.Slug}";
        var personPath = $"{root}/personnel/people/{person.Slug}";
        var path = $"{personPath}/affiliations";
        var original = new RecordPersonAffiliation(delivery.Id, today.AddDays(-20), null, 0);
        Assert.Empty((await ReadAsync(await client.GetAsync(path, token))).Periods);
        using var denied = await client.PostAsJsonAsync(path, original, token);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        await grants.ChangeAsync(
            owner.Id,
            new(PersonnelPermissions.ManageAffiliations, true, 0),
            token
        );

        using var draftRefused = await client.PostAsJsonAsync(
            $"{root}/personnel/people/{unpublished.Slug}/affiliations",
            original,
            token
        );
        using var foreignRefused = await client.PostAsJsonAsync(
            path,
            original with
            {
                DefinitionId = foreign.Id,
            },
            token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, draftRefused.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, foreignRefused.StatusCode);

        var operations = scope.GetRequiredService<IPersonAffiliations>();
        await Assert.ThrowsAsync<PersonnelValidationException>(() =>
            operations.RecordAsync(person.Slug, original with { DefinitionId = foreign.Id }, token)
        );
        var unit = await operations.RecordAsync(person.Slug, original, token);
        var both = await ReadAsync(
            await client.PostAsJsonAsync(
                path,
                new RecordPersonAffiliation(north.Id, today.AddDays(-15), null, unit.Version),
                token
            )
        );
        var future = new RecordPersonAffiliation(
            platform.Id,
            today.AddDays(10),
            null,
            both.Version
        );
        var scheduled = await ReadAsync(await client.PostAsJsonAsync(path, future, token));
        var move = Assert.Single(scheduled.Periods, item => item.DefinitionId == platform.Id);
        var previous = Assert.Single(scheduled.Periods, item => item.DefinitionId == delivery.Id);
        Assert.Equal(future.StartsOn.AddDays(-1), previous.EndsOn);
        Assert.Null(Assert.Single(scheduled.Periods, item => item.DefinitionId == north.Id).EndsOn);

        using var overlap = await client.PostAsJsonAsync(
            path,
            future with
            {
                ExpectedVersion = scheduled.Version,
            },
            token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, overlap.StatusCode);
        using var blockedArchive = await client.PostAsJsonAsync(
            $"{root}/structure/definitions/{platform.Id}/archive",
            new ArchiveStructureDefinition(third.Version),
            token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, blockedArchive.StatusCode);
        Assert.Contains(
            "organization.structure.has-personnel-affiliations",
            await blockedArchive.Content.ReadAsStringAsync(token),
            StringComparison.Ordinal
        );

        var cancelled = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{path}/{move.Id}/cancel",
                new CancelPersonAffiliation(scheduled.Version),
                token
            )
        );
        Assert.Null(Assert.Single(cancelled.Periods, item => item.Id == previous.Id).EndsOn);
        Assert.NotNull(Assert.Single(cancelled.Periods, item => item.Id == move.Id).CancelledAt);
        var transferred = await ReadAsync(
            await client.PostAsJsonAsync(
                path,
                future with
                {
                    StartsOn = today,
                    ExpectedVersion = cancelled.Version,
                },
                token
            )
        );
        Assert.Equal(
            today.AddDays(-1),
            Assert.Single(transferred.Periods, item => item.Id == previous.Id).EndsOn
        );
        var archived = await structure.ArchiveAsync(delivery.Id, new(third.Version), token);
        var history = await ReadAsync(await client.GetAsync(path, token));
        Assert.Contains(
            history.Definitions,
            item => item.Id == delivery.Id && item.IsArchived && item.Name == "Delivery"
        );
        Assert.Contains(history.Periods, item => item.Id == previous.Id);
        using var archiveRefused = await client.PostAsJsonAsync(
            path,
            original with
            {
                StartsOn = today.AddDays(60),
                ExpectedVersion = transferred.Version,
            },
            token
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, archiveRefused.StatusCode);

        var location = Assert.Single(transferred.Periods, item => item.DefinitionId == north.Id);
        var endLocation = $"{path}/{location.Id}/end";
        using var stale = await client.PostAsJsonAsync(
            endLocation,
            new EndPersonAffiliation(today.AddDays(2), cancelled.Version),
            token
        );
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var ended = await ReadAsync(
            await client.PostAsJsonAsync(
                endLocation,
                new EndPersonAffiliation(today.AddDays(2), transferred.Version),
                token
            )
        );
        Assert.Equal(
            today.AddDays(2),
            Assert.Single(ended.Periods, item => item.Id == location.Id).EndsOn
        );

        var fourth = await structure.CreateAsync(
            new(StructureDefinitionKind.Location, "Field office", null, archived.Version),
            token
        );
        var field = Assert.Single(fourth.Definitions, item => item.Name == "Field office");
        var competing = await Task.WhenAll(
            client.PostAsJsonAsync(
                path,
                new RecordPersonAffiliation(field.Id, today.AddDays(30), null, ended.Version),
                token
            ),
            client.PostAsJsonAsync(
                $"{root}/structure/definitions/{field.Id}/archive",
                new ArchiveStructureDefinition(fourth.Version),
                token
            )
        );
        using var write = competing[0];
        using var archive = competing[1];
        Assert.Single(competing, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(
            competing,
            response => response.StatusCode == HttpStatusCode.UnprocessableEntity
        );

        var audit = await client.GetFromJsonAsync<PersonHistoryEntry[]>(
            $"{personPath}/history",
            token
        );
        Assert.Contains(
            audit!.Select(entry => entry.Details).OfType<PersonAffiliationChangedV1>(),
            change =>
                change.RelatedBefore?.Id == previous.Id
                && change.RelatedAfter?.EndsOn == today.AddDays(-1)
        );

        async Task<PersonAffiliationWorkspace> ReadAsync(HttpResponseMessage response)
        {
            using (response)
            {
                Assert.True(
                    response.IsSuccessStatusCode,
                    await response.Content.ReadAsStringAsync(token)
                );
                return (
                    await response.Content.ReadFromJsonAsync<PersonAffiliationWorkspace>(token)
                )!;
            }
        }
    }

    private sealed record Session(string CsrfToken);
}
