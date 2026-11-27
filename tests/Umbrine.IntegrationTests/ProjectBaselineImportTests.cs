using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class ProjectBaselineImportTests(FoundationFixture fixture)
{
    private const string Accounts = "customer_account_source_key_v1,name\n";
    private const string Projects = "project_source_key_v1,name,customer_account_source_key\n";
    private const string Assignments =
        "project_assignment_source_key_v1,project_source_key,person_source_key,responsibility,starts_on,ends_on\n";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ProjectsImports_ApplyMatchedCorrections_PreserveIdentitiesAndReportableDates()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Project imports", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        var importer = scope.GetRequiredService<IProjectBaselineImport>();
        var catalogue = scope.GetRequiredService<IProjectCatalogue>();
        var assignmentReader = scope.GetRequiredService<IProjectAssignments>();
        var directory = scope.GetRequiredService<IProjectTimeReportingDirectory>();

        async Task Apply(ProjectImportDataset dataset, string csv)
        {
            await using var previewScope = fixture.Services(owner.Id, organization.Id);
            var preview = await previewScope
                .GetRequiredService<IProjectBaselineImport>()
                .PreviewAsync(dataset, new(csv), Token);
            Assert.NotNull(preview.Revision);

            await using var applyScope = fixture.Services(owner.Id, organization.Id);
            await applyScope
                .GetRequiredService<IProjectBaselineImport>()
                .ApplyAsync(dataset, new(csv, preview.Revision), Token);
        }

        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            importer.PreviewAsync(ProjectImportDataset.CustomerAccounts, new(Accounts), Token)
        );
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            importer.PreviewAsync(ProjectImportDataset.Assignments, new(Assignments), Token)
        );

        const string projectCsv = Projects + "build,Delivery,client\ninternal,Internal,\n";
        var missing = await importer.PreviewAsync(
            ProjectImportDataset.Projects,
            new(projectCsv),
            Token
        );
        Assert.Null(missing.Revision);
        Assert.Equal("import.project-account-missing", missing.Rows[0].Error);
        await Assert.ThrowsAsync<ProjectImportConflictException>(() =>
            importer.ApplyAsync(ProjectImportDataset.Projects, new(projectCsv, ""), Token)
        );
        Assert.Empty((await catalogue.GetCatalogueAsync(Token)).Projects);

        await Apply(ProjectImportDataset.CustomerAccounts, Accounts + "client,Northstar\n");
        await Apply(ProjectImportDataset.Projects, projectCsv);
        var initial = await catalogue.GetCatalogueAsync(Token);
        var client = Assert.Single(initial.CustomerAccounts);
        var project = Assert.Single(initial.Projects, item => item.CustomerAccountId == client.Id);
        Assert.Contains(initial.Projects, item => item.CustomerAccountId is null);

        await Apply(ProjectImportDataset.CustomerAccounts, Accounts + "client,Northstar Labs\n");
        await Apply(ProjectImportDataset.Projects, Projects + "build,Atlas Delivery,client\n");
        var corrected = await catalogue.GetCatalogueAsync(Token);
        Assert.Equal("Northstar Labs", Assert.Single(corrected.CustomerAccounts).Name);
        Assert.Equal(client.Id, Assert.Single(corrected.CustomerAccounts).Id);
        var renamed = Assert.Single(corrected.Projects, item => item.Id == project.Id);
        Assert.Equal("Atlas Delivery", renamed.Name);
        Assert.Equal(client.Id, renamed.CustomerAccountId);
        Assert.Equal(2, corrected.Projects.Count);

        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        await grants.ChangeAsync(owner.Id, new(PersonnelPermissions.Manage, true, 0), Token);
        var personnel = scope.GetRequiredService<IPersonnelBaselineImport>();
        const string peopleCsv =
            "person_source_key_v1,display_name,contact_email\nriley,Riley Chen,\n";
        var peoplePreview = await personnel.PreviewAsync(new(peopleCsv), Token);
        Assert.NotNull(peoplePreview.Revision);
        await personnel.ApplyAsync(new(peopleCsv, peoplePreview.Revision), Token);

        const string assignmentCsv =
            Assignments + "riley-delivery,build,riley,Platform Engineer,2025-01-06,\n";
        await Apply(ProjectImportDataset.Assignments, assignmentCsv);
        var recorded = Assert.Single(
            await assignmentReader.ListAssignmentsAsync(project.Id, Token)
        );
        Assert.Equal(new DateOnly(2025, 1, 6), recorded.StartsOn);
        Assert.Null(recorded.EndsOn);

        var unchanged = await importer.PreviewAsync(
            ProjectImportDataset.Assignments,
            new(assignmentCsv),
            Token
        );
        Assert.Equal(BaselineImportAction.Unchanged, Assert.Single(unchanged.Rows).Action);
        await Apply(ProjectImportDataset.Assignments, assignmentCsv);
        const string correction =
            Assignments + "riley-delivery,build,riley,Delivery Lead,2025-01-06,2025-04-30\n";
        await Apply(ProjectImportDataset.Assignments, correction);
        var changed = Assert.Single(await assignmentReader.ListAssignmentsAsync(project.Id, Token));
        Assert.Equal(recorded.Id, changed.Id);
        Assert.Equal("Delivery Lead", changed.Responsibility);
        Assert.Equal(new DateOnly(2025, 4, 30), changed.EndsOn);
        Assert.NotNull(
            await directory.FindProjectForWorkDateAsync(
                changed.PersonId,
                new(2025, 4, 30),
                project.Id,
                Token
            )
        );
        Assert.Null(
            await directory.FindProjectForWorkDateAsync(
                changed.PersonId,
                new(2025, 5, 1),
                project.Id,
                Token
            )
        );

        await using var fresh = fixture.Services(owner.Id, organization.Id);
        var validation = await fresh
            .GetRequiredService<IProjectBaselineImport>()
            .PreviewAsync(
                ProjectImportDataset.Assignments,
                new(correction.Replace("2025-01-06", "2025-01-07", StringComparison.Ordinal)),
                Token
            );
        Assert.Equal(
            "import.project-assignment-identity-changed",
            Assert.Single(validation.Rows).Error
        );
    }

    [Fact]
    public async Task ProjectsImports_ProjectAndAccountClose_InvalidatePreviewsAndBlockNewParticipation()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Closed project imports", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await grants.ChangeAsync(owner.Id, new(ProjectPermissions.ManageCatalogue, true, 0), Token);
        await grants.ChangeAsync(
            owner.Id,
            new(ProjectPermissions.ManageAssignments, true, 0),
            Token
        );
        var importer = scope.GetRequiredService<IProjectBaselineImport>();

        const string accountsCsv = Accounts + "client,Northstar\n";
        var preview = await importer.PreviewAsync(
            ProjectImportDataset.CustomerAccounts,
            new(accountsCsv),
            Token
        );
        Assert.NotNull(preview.Revision);
        await importer.ApplyAsync(
            ProjectImportDataset.CustomerAccounts,
            new(accountsCsv, preview.Revision),
            Token
        );
        const string projectCsv = Projects + "build,Delivery,client\n";
        preview = await importer.PreviewAsync(
            ProjectImportDataset.Projects,
            new(projectCsv),
            Token
        );
        Assert.NotNull(preview.Revision);
        await importer.ApplyAsync(
            ProjectImportDataset.Projects,
            new(projectCsv, preview.Revision),
            Token
        );

        var catalogue = await scope
            .GetRequiredService<IProjectCatalogue>()
            .GetCatalogueAsync(Token);
        var project = Assert.Single(catalogue.Projects);
        var account = Assert.Single(catalogue.CustomerAccounts);
        const string correction = Projects + "build,Atlas Delivery,client\n";
        preview = await importer.PreviewAsync(
            ProjectImportDataset.Projects,
            new(correction),
            Token
        );
        Assert.NotNull(preview.Revision);

        await using (var lifecycleScope = fixture.Services(owner.Id, organization.Id))
        {
            var lifecycle = lifecycleScope.GetRequiredService<IProjectLifecycle>();
            await lifecycle.CompleteAsync(project.Id, new(new(2025, 4, 30), []), Token);
            await lifecycle.CloseCustomerAccountAsync(account.Id, Token);
        }

        await using var fresh = fixture.Services(owner.Id, organization.Id);
        var recheck = fresh.GetRequiredService<IProjectBaselineImport>();
        await Assert.ThrowsAsync<ProjectImportConflictException>(() =>
            recheck.ApplyAsync(
                ProjectImportDataset.Projects,
                new(correction, preview.Revision),
                Token
            )
        );
        var rejected = await recheck.PreviewAsync(
            ProjectImportDataset.Projects,
            new(Projects + "new,Another project,client\n"),
            Token
        );
        Assert.Null(rejected.Revision);
        Assert.Equal("projects.customer-account.closed", Assert.Single(rejected.Rows).Error);
        var replay = await recheck.PreviewAsync(
            ProjectImportDataset.Projects,
            new(projectCsv),
            Token
        );
        Assert.Equal(BaselineImportAction.Unchanged, Assert.Single(replay.Rows).Action);
    }
}
