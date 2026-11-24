using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OrganizationStructureTests(FoundationFixture fixture)
{
    [Fact]
    public async Task Structure_DirectManagementAndLifecycle_PreservesAuthorizationGraphAndHistory()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organizations = global.GetRequiredService<IOrganizationAccess>();
        var first = await organizations.CreateAsync("Structure Aster", cancellationToken);
        var second = await organizations.CreateAsync("Structure Birch", cancellationToken);

        using var client = fixture.Client(subject);
        var session = await client.GetFromJsonAsync<Session>("/api/session", cancellationToken);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        var path = $"/api/organizations/{first.Slug}/structure";
        var secondPath = $"/api/organizations/{second.Slug}/structure";
        var firstCommand = new CreateStructureDefinition(
            StructureDefinitionKind.BusinessUnit,
            "Delivery",
            null,
            0
        );

        var empty = await client.GetFromJsonAsync<OrganizationStructureWorkspace>(
            path,
            cancellationToken
        );
        Assert.Empty(empty!.Definitions);
        using var forbidden = await client.PostAsJsonAsync(
            $"{path}/definitions",
            firstCommand,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        foreach (var organizationId in new[] { first.Id, second.Id })
        {
            await using var scope = fixture.Services(owner.Id, organizationId);
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(
                    owner.Id,
                    new(OrganizationStructurePermissions.Manage, true, 0),
                    cancellationToken
                );
        }

        var root = await ReadAsync(
            await client.PostAsJsonAsync($"{path}/definitions", firstCommand, cancellationToken)
        );
        var businessUnit = Assert.Single(root.Definitions);
        using var foreignParent = await client.PostAsJsonAsync(
            $"{secondPath}/definitions",
            new CreateStructureDefinition(
                StructureDefinitionKind.Department,
                "Support",
                businessUnit.Id,
                0
            ),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, foreignParent.StatusCode);

        var next = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{path}/definitions",
                new CreateStructureDefinition(
                    StructureDefinitionKind.Department,
                    "Engineering",
                    businessUnit.Id,
                    root.Version
                ),
                cancellationToken
            )
        );
        var department = Assert.Single(
            next.Definitions,
            row => row.Kind == StructureDefinitionKind.Department
        );
        Assert.Equal(businessUnit.Id, department.ParentId);
        using var duplicate = await client.PostAsJsonAsync(
            $"{path}/definitions",
            new CreateStructureDefinition(
                StructureDefinitionKind.Department,
                " engineering ",
                null,
                next.Version
            ),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicate.StatusCode);
        using var locationParent = await client.PostAsJsonAsync(
            $"{path}/definitions",
            new CreateStructureDefinition(
                StructureDefinitionKind.Location,
                "Kyiv",
                businessUnit.Id,
                next.Version
            ),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, locationParent.StatusCode);
        using var cycle = await client.PutAsJsonAsync(
            $"{path}/definitions/{businessUnit.Id}",
            new ReviseStructureDefinition("Delivery", department.Id, next.Version),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cycle.StatusCode);
        using var hasChildren = await client.PostAsJsonAsync(
            $"{path}/definitions/{businessUnit.Id}/archive",
            new ArchiveStructureDefinition(next.Version),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, hasChildren.StatusCode);

        var renamed = await ReadAsync(
            await client.PutAsJsonAsync(
                $"{path}/definitions/{department.Id}",
                new ReviseStructureDefinition("Product Engineering", businessUnit.Id, next.Version),
                cancellationToken
            )
        );
        using var stale = await client.PostAsJsonAsync(
            $"{path}/definitions/{department.Id}/archive",
            new ArchiveStructureDefinition(next.Version),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var archivedChild = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{path}/definitions/{department.Id}/archive",
                new ArchiveStructureDefinition(renamed.Version),
                cancellationToken
            )
        );
        var archivedBoth = await ReadAsync(
            await client.PostAsJsonAsync(
                $"{path}/definitions/{businessUnit.Id}/archive",
                new ArchiveStructureDefinition(archivedChild.Version),
                cancellationToken
            )
        );
        Assert.Equal(2, archivedBoth.Definitions.Count);
        Assert.All(archivedBoth.Definitions, row => Assert.NotNull(row.ArchivedAt));
        Assert.Equal(
            businessUnit.Id,
            Assert.Single(archivedBoth.Definitions, row => row.Id == department.Id).ParentId
        );
        using var archivedParent = await client.PostAsJsonAsync(
            $"{path}/definitions",
            new CreateStructureDefinition(
                StructureDefinitionKind.Department,
                "Support",
                businessUnit.Id,
                archivedBoth.Version
            ),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.UnprocessableEntity, archivedParent.StatusCode);

        var history = await client.GetFromJsonAsync<OrganizationHistoryEntry[]>(
            $"/api/organizations/{first.Slug}/history",
            cancellationToken
        );
        var changes = history!
            .Select(item => item.Details)
            .OfType<OrganizationStructureChangedV1>()
            .ToArray();
        Assert.Equal(5, changes.Length);
        Assert.Contains(
            changes,
            change =>
                change.Before?.Name == "Engineering" && change.After.Name == "Product Engineering"
        );

        async Task<OrganizationStructureWorkspace> ReadAsync(HttpResponseMessage response)
        {
            using (response)
            {
                Assert.True(
                    response.IsSuccessStatusCode,
                    await response.Content.ReadAsStringAsync(cancellationToken)
                );
                return (
                    await response.Content.ReadFromJsonAsync<OrganizationStructureWorkspace>(
                        cancellationToken
                    )
                )!;
            }
        }
    }

    private sealed record Session(string CsrfToken);
}
