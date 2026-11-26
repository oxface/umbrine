using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class ProjectDepartmentOwnershipTests(FoundationFixture fixture)
{
    [Fact]
    public async Task DepartmentOwnership_TransferAndRetire_KeepIndependentOwnersAndNamedHistory()
    {
        var token = TestContext.Current.CancellationToken;
        var subject = Guid.NewGuid().ToString();
        var actor = await fixture.Account(subject);
        await using var global = fixture.Services(actor.Id, null);
        var organizations = global.GetRequiredService<IOrganizationAccess>();
        var organization = await organizations.CreateAsync("Ownership Aster", token);
        var other = await organizations.CreateAsync("Ownership Birch", token);
        await using var scope = fixture.Services(actor.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        var catalogueGrant = await grants.ChangeAsync(
            actor.Id,
            new(ProjectPermissions.ManageCatalogue, true, 0),
            token
        );
        await grants.ChangeAsync(
            actor.Id,
            new(OrganizationStructurePermissions.Manage, true, 0),
            token
        );

        var structure = scope.GetRequiredService<IOrganizationStructure>();
        var first = await structure.CreateAsync(
            new(StructureDefinitionKind.Department, "Sales", null, 0),
            token
        );
        var sales = Assert.Single(first.Definitions);
        var second = await structure.CreateAsync(
            new(StructureDefinitionKind.Department, "Engineering", null, first.Version),
            token
        );
        var engineering = Assert.Single(second.Definitions, item => item.Name == "Engineering");
        var third = await structure.CreateAsync(
            new(StructureDefinitionKind.BusinessUnit, "Consulting", null, second.Version),
            token
        );
        var consulting = Assert.Single(third.Definitions, item => item.Name == "Consulting");

        await using var otherScope = fixture.Services(actor.Id, other.Id);
        await otherScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(actor.Id, new(OrganizationStructurePermissions.Manage, true, 0), token);
        var foreign = Assert.Single(
            (
                await otherScope
                    .GetRequiredService<IOrganizationStructure>()
                    .CreateAsync(
                        new(StructureDefinitionKind.Department, "Other department", null, 0),
                        token
                    )
            ).Definitions
        );

        var catalogue = scope.GetRequiredService<IProjectCatalogue>();
        var account = await catalogue.CreateCustomerAccountAsync(new("Northstar"), token);
        var project = await catalogue.CreateProjectAsync(new("Atlas", account.Id), token);
        var internalProject = await catalogue.CreateProjectAsync(new("Mentoring", null), token);

        using var client = fixture.Client(subject);
        var session = await client.GetFromJsonAsync<Session>("/api/session", token);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!.CsrfToken);
        var root = $"/api/organizations/{organization.Slug}";
        var accountPath = $"{root}/projects/customer-accounts/{account.Id}/ownership";
        var projectPath = $"{root}/projects/{project.Id}/ownership";
        var internalProjectPath = $"{root}/projects/{internalProject.Id}/ownership";

        var initial = await ReadOwnershipAsync(await client.GetAsync(projectPath, token));
        Assert.Null(initial.Department);
        Assert.Equal(0, initial.Version);
        Assert.Empty(initial.History);
        Assert.Equal(
            ["Engineering", "Sales"],
            initial.EligibleDepartments.Select(item => item.Name)
        );

        await ExpectTransferStatusAsync(
            projectPath,
            consulting.Id,
            0,
            HttpStatusCode.UnprocessableEntity
        );
        await ExpectTransferStatusAsync(
            projectPath,
            foreign.Id,
            0,
            HttpStatusCode.UnprocessableEntity
        );
        var relationship = await TransferAsync(accountPath, sales.Id, 0);
        var delivery = await TransferAsync(projectPath, engineering.Id, 0);
        var mentoring = await TransferAsync(internalProjectPath, sales.Id, 0);
        Assert.Equal(sales.Id, relationship.Department?.Id);
        Assert.Equal(engineering.Id, delivery.Department?.Id);
        Assert.Equal(sales.Id, mentoring.Department?.Id);
        Assert.Equal(actor.Id.ToString("D"), Assert.Single(delivery.History).ActorId);
        Assert.Equal(
            1,
            (await TransferAsync(projectPath, engineering.Id, delivery.Version)).Version
        );
        Assert.Single(
            (await ReadOwnershipAsync(await client.GetAsync(projectPath, token))).History
        );
        await ExpectTransferStatusAsync(projectPath, null, 0, HttpStatusCode.Conflict);

        using var blocked = await ArchiveAsync(sales.Id, third.Version);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, blocked.StatusCode);
        var problem = await blocked.Content.ReadFromJsonAsync<JsonElement>(token);
        Assert.Equal(
            OrganizationStructureRetirementBlockedException.Code,
            problem.GetProperty("title").GetString()
        );
        var references = problem.GetProperty("ownershipReferences");
        Assert.Contains(
            references.EnumerateArray(),
            item =>
                item.GetProperty("kind").GetString() == "customer-account"
                && item.GetProperty("name").GetString() == account.Name
        );
        Assert.Contains(
            references.EnumerateArray(),
            item =>
                item.GetProperty("kind").GetString() == "project"
                && item.GetProperty("name").GetString() == internalProject.Name
        );
        Assert.Equal(2, references.GetArrayLength());

        var revoked = await grants.ChangeAsync(
            actor.Id,
            new(ProjectPermissions.ManageCatalogue, false, catalogueGrant.Version),
            token
        );
        using var redacted = await ArchiveAsync(sales.Id, third.Version);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, redacted.StatusCode);
        Assert.False(
            (await redacted.Content.ReadFromJsonAsync<JsonElement>(token)).TryGetProperty(
                "ownershipReferences",
                out _
            )
        );
        using var denied = await client.GetAsync(accountPath, token);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        await grants.ChangeAsync(
            actor.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            token
        );
        Assert.Equal(
            sales.Id,
            (await ReadOwnershipAsync(await client.GetAsync(accountPath, token))).Department?.Id
        );
        await ExpectTransferStatusAsync(
            accountPath,
            null,
            relationship.Version,
            HttpStatusCode.Forbidden
        );
        await grants.ChangeAsync(
            actor.Id,
            new(ProjectPermissions.ManageCatalogue, true, revoked.Version),
            token
        );

        await TransferAsync(accountPath, null, relationship.Version);
        await TransferAsync(internalProjectPath, engineering.Id, mentoring.Version);
        using var archived = await ArchiveAsync(sales.Id, third.Version);
        Assert.Equal(HttpStatusCode.OK, archived.StatusCode);
        var archivedStructure = (
            await archived.Content.ReadFromJsonAsync<OrganizationStructureWorkspace>(token)
        )!;
        await ExpectTransferStatusAsync(
            projectPath,
            sales.Id,
            delivery.Version,
            HttpStatusCode.UnprocessableEntity
        );
        var updated = await ReadOwnershipAsync(await client.GetAsync(accountPath, token));
        Assert.Null(updated.Department);
        Assert.Equal("Sales", updated.History[0].Previous?.Name);
        Assert.DoesNotContain(updated.EligibleDepartments, item => item.Id == sales.Id);
        Assert.Equal(
            engineering.Id,
            (await ReadOwnershipAsync(await client.GetAsync(projectPath, token))).Department?.Id
        );

        var fourth = await structure.CreateAsync(
            new(StructureDefinitionKind.Department, "Operations", null, archivedStructure.Version),
            token
        );
        var operations = Assert.Single(fourth.Definitions, item => item.Name == "Operations");
        var competing = await Task.WhenAll(
            client.PutAsJsonAsync(
                accountPath,
                new ChangeDepartmentOwnership(operations.Id, updated.Version),
                token
            ),
            ArchiveAsync(operations.Id, fourth.Version)
        );
        using var transferResult = competing[0];
        using var archiveResult = competing[1];
        Assert.Single(competing, result => result.StatusCode == HttpStatusCode.OK);
        Assert.Single(competing, result => result.StatusCode == HttpStatusCode.UnprocessableEntity);

        Task<HttpResponseMessage> ArchiveAsync(Guid id, long version) =>
            client.PostAsJsonAsync(
                $"{root}/structure/definitions/{id}/archive",
                new ArchiveStructureDefinition(version),
                token
            );

        async Task<DepartmentOwnershipWorkspace> TransferAsync(
            string path,
            Guid? departmentId,
            long version
        ) =>
            await ReadOwnershipAsync(
                await client.PutAsJsonAsync(
                    path,
                    new ChangeDepartmentOwnership(departmentId, version),
                    token
                )
            );

        async Task ExpectTransferStatusAsync(
            string path,
            Guid? departmentId,
            long version,
            HttpStatusCode status
        )
        {
            using var response = await client.PutAsJsonAsync(
                path,
                new ChangeDepartmentOwnership(departmentId, version),
                token
            );
            Assert.Equal(status, response.StatusCode);
        }

        async Task<DepartmentOwnershipWorkspace> ReadOwnershipAsync(HttpResponseMessage response)
        {
            using (response)
            {
                Assert.True(
                    response.IsSuccessStatusCode,
                    await response.Content.ReadAsStringAsync(token)
                );
                return (
                    await response.Content.ReadFromJsonAsync<DepartmentOwnershipWorkspace>(token)
                )!;
            }
        }
    }

    private sealed record Session(string CsrfToken);
}
