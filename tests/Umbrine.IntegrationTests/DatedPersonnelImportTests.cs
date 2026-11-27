using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class DatedPersonnelImportTests(FoundationFixture fixture)
{
    private const string Affiliations =
        "affiliation_source_key_v1,person_source_key,structure_source_key,starts_on,ends_on\n";
    private const string Managers =
        "manager_assignment_source_key_v1,person_source_key,manager_source_key,starts_on,ends_on\n";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AffiliationImport_CorrectsMatchedPeriodAndRejectsOverlap_RecordsExplicitDates()
    {
        var (userId, organizationId) = await PrepareAsync("Affiliation imports");
        await using var scope = fixture.Services(userId, organizationId);
        var importer = scope.GetRequiredService<IPersonnelAffiliationImport>();
        var timeline = scope.GetRequiredService<IPersonAffiliations>();
        var riley = (await scope.GetRequiredService<IPeople>().ListAsync(Token)).Single(person =>
            person.DisplayName == "Riley Chen"
        );
        var initial =
            Affiliations
            + "unit-a,riley,engineering,2025-01-01,2025-03-31\n"
            + "site-a,riley,kyiv,2025-01-01,\n";

        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            importer.PreviewAsync(new(initial), Token)
        );
        await GrantAsync(scope, userId, PersonnelPermissions.ManageAffiliations);
        var preview = await importer.PreviewAsync(new(initial), Token);
        Assert.NotNull(preview.Revision);
        Assert.All(preview.Rows, row => Assert.Equal(BaselineImportAction.Create, row.Action));
        Assert.Empty((await timeline.GetAsync(riley.Slug, Token)).Periods);
        await importer.ApplyAsync(new(initial, preview.Revision), Token);
        var original = (await timeline.GetAsync(riley.Slug, Token)).Periods;
        var unit = original.Single(item => item.Kind == PersonAffiliationKind.Unit);
        Assert.Equal(new DateOnly(2025, 3, 31), unit.EndsOn);

        var overlap = Affiliations + "unit-b,riley,platform,2025-03-20,\n";
        var invalid = await importer.PreviewAsync(new(overlap), Token);
        Assert.Null(invalid.Revision);
        Assert.Equal("personnel.affiliation.overlap", Assert.Single(invalid.Rows).Error);
        Assert.Equal(2, (await timeline.GetAsync(riley.Slug, Token)).Periods.Count);

        var correction =
            Affiliations
            + "unit-b,riley,engineering,2025-03-01,\n"
            + "unit-a,riley,platform,2025-01-01,2025-02-28\n";
        var corrected = await importer.PreviewAsync(new(correction), Token);
        Assert.NotNull(corrected.Revision);
        Assert.Equal(BaselineImportAction.Update, corrected.Rows[1].Action);
        await importer.ApplyAsync(new(correction, corrected.Revision), Token);
        var latest = (await timeline.GetAsync(riley.Slug, Token)).Periods;
        var revised = latest.Single(item => item.Id == unit.Id);
        Assert.Equal(new DateOnly(2025, 2, 28), revised.EndsOn);
        Assert.NotEqual(unit.DefinitionId, revised.DefinitionId);
        Assert.Contains(
            original.Single(item => item.Kind == PersonAffiliationKind.Location),
            latest
        );
        Assert.Equal(3, latest.Count);
        Assert.All(
            (await importer.PreviewAsync(new(correction), Token)).Rows,
            row => Assert.Equal(BaselineImportAction.Unchanged, row.Action)
        );
        var history = await scope.GetRequiredService<IPeople>().HistoryAsync(riley.Slug, Token);
        Assert.Contains(
            history,
            entry => entry.Details is PersonAffiliationImportedV1 { SourceKey: "unit-b" }
        );

        var movedStart = Affiliations + "unit-a,riley,engineering,2024-12-31,2025-02-28\n";
        var movedPreview = await importer.PreviewAsync(new(movedStart), Token);
        Assert.Equal(
            "import.relationship-identity-changed",
            Assert.Single(movedPreview.Rows).Error
        );
    }

    [Fact]
    public async Task ManagerImport_ValidatesFinalDatedGraphAndKeepsIdentity_AppliesOnlyValidFile()
    {
        var (userId, organizationId) = await PrepareAsync("Manager imports");
        await using var scope = fixture.Services(userId, organizationId);
        await GrantAsync(scope, userId, PersonnelPermissions.ManageReportingLines);
        var importer = scope.GetRequiredService<IPersonnelManagerImport>();
        var people = scope.GetRequiredService<IPeople>();
        var riley = (await people.ListAsync(Token)).Single(person =>
            person.DisplayName == "Riley Chen"
        );
        var managers = scope.GetRequiredService<IPersonReportingLines>();
        var conflict = Managers + "m1,riley,jordan,2025-01-01,\nm2,jordan,riley,2025-02-01,\n";
        var invalid = await importer.PreviewAsync(new(conflict), Token);
        Assert.Null(invalid.Revision);
        Assert.All(invalid.Rows, row => Assert.Equal("personnel.reporting-line.cycle", row.Error));
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            importer.ApplyAsync(new(conflict, ""), Token)
        );
        Assert.Empty((await managers.GetAsync(riley.Slug, Token)).Periods);

        var valid =
            Managers + "m1,riley,jordan,2025-01-01,2025-01-31\nm2,jordan,riley,2025-02-01,\n";
        var preview = await importer.PreviewAsync(new(valid), Token);
        Assert.NotNull(preview.Revision);
        await importer.ApplyAsync(new(valid, preview.Revision), Token);
        var original = Assert.Single((await managers.GetAsync(riley.Slug, Token)).Periods);
        Assert.Equal("Jordan Vale", original.Manager.DisplayName);

        var fix = Managers + "m1,riley,taylor,2025-01-01,2025-02-15\n";
        var update = await importer.PreviewAsync(new(fix), Token);
        Assert.NotNull(update.Revision);
        Assert.Equal(BaselineImportAction.Update, Assert.Single(update.Rows).Action);
        await importer.ApplyAsync(new(fix, update.Revision), Token);
        var corrected = Assert.Single((await managers.GetAsync(riley.Slug, Token)).Periods);
        Assert.Equal(original.Id, corrected.Id);
        Assert.Equal("Taylor Lane", corrected.Manager.DisplayName);
        Assert.Equal(new DateOnly(2025, 2, 15), corrected.EndsOn);
        Assert.Contains(
            await people.HistoryAsync(riley.Slug, Token),
            entry => entry.Details is PersonManagerImportedV1 { SourceKey: "m1" }
        );
        Assert.Equal(
            BaselineImportAction.Unchanged,
            Assert.Single((await importer.PreviewAsync(new(fix), Token)).Rows).Action
        );
    }

    private async Task<(Guid UserId, Guid OrganizationId)> PrepareAsync(string name)
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync(name, Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await GrantAsync(scope, owner.Id, PersonnelPermissions.Manage);
        await GrantAsync(scope, owner.Id, OrganizationStructurePermissions.Manage);
        const string peopleCsv =
            "person_source_key_v1,display_name,contact_email\n"
            + "riley,Riley Chen,\njordan,Jordan Vale,\ntaylor,Taylor Lane,\n";
        var people = scope.GetRequiredService<IPersonnelBaselineImport>();
        var peoplePreview = await people.PreviewAsync(new(peopleCsv), Token);
        Assert.NotNull(peoplePreview.Revision);
        await people.ApplyAsync(new(peopleCsv, peoplePreview.Revision), Token);

        const string structureCsv =
            "structure_source_key_v1,kind,name,parent_source_key\n"
            + "engineering,Department,Engineering,\nplatform,Department,Platform,\nkyiv,Location,Kyiv,\n";
        var structure = scope.GetRequiredService<IOrganizationStructureBaselineImport>();
        var structurePreview = await structure.PreviewAsync(new(structureCsv), Token);
        Assert.NotNull(structurePreview.Revision);
        await structure.ApplyAsync(new(structureCsv, structurePreview.Revision), Token);
        return (owner.Id, organization.Id);
    }

    private static async Task GrantAsync(
        IServiceProvider services,
        Guid userId,
        string permission
    ) =>
        await services
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(userId, new(permission, true, 0), Token);
}
