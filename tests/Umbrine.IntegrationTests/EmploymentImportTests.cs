using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class EmploymentImportTests(FoundationFixture fixture)
{
    private const string Header = "person_source_key_v1,starts_on,verification_source\n";
    private const string First = "riley,2024-01-15,PreviousHrSystem\n";
    private const string Second = "jordan,2024-02-01,EmploymentAgreement\n";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EmploymentImport_ValidFile_CreatesVerifiedPeriodsAndReplaysAsUnchanged()
    {
        var (userId, organizationId, riley, jordan) = await PrepareAsync();
        await using var scope = fixture.Services(userId, organizationId);
        var importer = scope.GetRequiredService<IPersonnelEmploymentImport>();
        var employment = scope.GetRequiredService<IPersonEmployment>();
        var people = scope.GetRequiredService<IPeople>();
        const string csv = Header + First + Second;

        var preview = await importer.PreviewAsync(new(csv), Token);
        Assert.NotNull(preview.Revision);
        Assert.All(preview.Rows, row => Assert.Equal(BaselineImportAction.Create, row.Action));
        Assert.Empty((await employment.GetAsync(riley, Token)).Periods);
        await importer.ApplyAsync(new(csv, preview.Revision), Token);

        var first = Assert.Single((await employment.GetAsync(riley, Token)).Periods);
        Assert.Equal(new DateOnly(2024, 1, 15), first.StartOn);
        Assert.Equal(ExistingEmploymentSource.PreviousHrSystem, first.ExistingSource);
        var second = Assert.Single((await employment.GetAsync(jordan, Token)).Periods);
        Assert.Equal(ExistingEmploymentSource.EmploymentAgreement, second.ExistingSource);
        var recorded = Assert.Single(
            await people.HistoryAsync(riley, Token),
            entry => entry.Details is ExistingEmploymentRecordedV1
        );
        Assert.Equal(userId.ToString("D"), recorded.ActorId);
        Assert.Equal(
            new ExistingEmploymentRecordedV1(
                first.Id,
                new DateOnly(2024, 1, 15),
                ExistingEmploymentSource.PreviousHrSystem
            ),
            recorded.Details
        );

        var replay = await importer.PreviewAsync(new(csv), Token);
        Assert.NotNull(replay.Revision);
        Assert.All(replay.Rows, row => Assert.Equal(BaselineImportAction.Unchanged, row.Action));
        await importer.ApplyAsync(new(csv, replay.Revision), Token);
        Assert.Equal(first, Assert.Single((await employment.GetAsync(riley, Token)).Periods));
        Assert.Single(
            await people.HistoryAsync(riley, Token),
            entry => entry.Details is ExistingEmploymentRecordedV1
        );
    }

    [Fact]
    public async Task EmploymentImport_InvalidOrStaleFile_LeavesEveryNewPeriodUnrecorded()
    {
        var (userId, organizationId, riley, jordan) = await PrepareAsync();
        await using var scope = fixture.Services(userId, organizationId);
        var importer = scope.GetRequiredService<IPersonnelEmploymentImport>();
        var employment = scope.GetRequiredService<IPersonEmployment>();

        const string invalid =
            Header
            + First
            + "missing,2024-02-01,PreviousHrSystem\n"
            + "jordan,2024-02-30,OtherPersonnelRecord\n"
            + Second;
        var blocked = await importer.PreviewAsync(new(invalid), Token);
        Assert.Null(blocked.Revision);
        Assert.Collection(
            blocked.Rows,
            row => Assert.Equal(BaselineImportAction.Create, row.Action),
            row => Assert.Equal("import.relationship-person-missing", row.Error),
            row => Assert.Equal("import.employment-date-format", row.Error),
            row => Assert.Equal("import.source-key-duplicate", row.Error)
        );
        var unsupportedSource = await importer.PreviewAsync(
            new(Header + "jordan,2024-02-01,2\n"),
            Token
        );
        Assert.Equal(
            "import.employment-source-invalid",
            Assert.Single(unsupportedSource.Rows).Error
        );
        var future = await importer.PreviewAsync(
            new(Header + "jordan,2099-02-01,PreviousHrSystem\n"),
            Token
        );
        Assert.Equal(
            "personnel.employment.existing-start-in-future",
            Assert.Single(future.Rows).Error
        );

        const string valid = Header + First + Second;
        var ready = await importer.PreviewAsync(new(valid), Token);
        Assert.NotNull(ready.Revision);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            importer.ApplyAsync(new(invalid, ready.Revision), Token)
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            importer.ApplyAsync(new(Header + First, ready.Revision), Token)
        );
        Assert.Empty((await employment.GetAsync(riley, Token)).Periods);

        var manual = new RecordExistingEmployment(
            Guid.NewGuid(),
            new(2024, 2, 1),
            ExistingEmploymentSource.OtherPersonnelRecord
        );
        await employment.RecordExistingAsync(jordan, manual, Token);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            importer.ApplyAsync(new(valid, ready.Revision), Token)
        );
        Assert.Empty((await employment.GetAsync(riley, Token)).Periods);
        Assert.Equal(
            manual.RecordId,
            Assert.Single((await employment.GetAsync(jordan, Token)).Periods).Id
        );
        Assert.Equal(
            "import.employment-period-conflict",
            (await importer.PreviewAsync(new(valid), Token)).Rows[1].Error
        );
    }

    [Fact]
    public async Task EmploymentImport_ManualMatchAndHiringOverlap_RespectsEachRecordedPeriod()
    {
        var (userId, organizationId, riley, jordan) = await PrepareAsync();
        await using var scope = fixture.Services(userId, organizationId);
        var importer = scope.GetRequiredService<IPersonnelEmploymentImport>();
        var employment = scope.GetRequiredService<IPersonEmployment>();
        var people = scope.GetRequiredService<IPeople>();
        var manual = new RecordExistingEmployment(
            Guid.NewGuid(),
            new(2024, 1, 15),
            ExistingEmploymentSource.PreviousHrSystem
        );
        await employment.RecordExistingAsync(riley, manual, Token);
        const string csv = Header + First;
        Assert.Equal(
            BaselineImportAction.Unchanged,
            Assert.Single((await importer.PreviewAsync(new(csv), Token)).Rows).Action
        );

        await GrantAsync(scope, userId, PersonnelPermissions.AssignHr);
        await GrantAsync(scope, userId, OffboardingPermissions.Manage);
        var person = await people.GetAsync(riley, Token);
        await people.ChangeResponsibleHrAsync(riley, new(userId, true, person.Version), Token);
        await employment.RecordEndAsync(
            riley,
            manual.RecordId,
            new(new(2024, 3, 1), DepartureReason.Resignation, "Restricted note"),
            Token
        );
        var replay = await importer.PreviewAsync(new(csv), Token);
        Assert.NotNull(replay.Revision);
        var match = Assert.Single(replay.Rows);
        Assert.Equal(BaselineImportAction.Unchanged, match.Action);
        Assert.Equal("2024-01-15 – 2024-03-01", match.Detail);
        await importer.ApplyAsync(new(csv, replay.Revision), Token);
        Assert.Equal(
            manual.RecordId,
            Assert.Single((await employment.GetAsync(riley, Token)).Periods).Id
        );
        Assert.Single(
            await people.HistoryAsync(riley, Token),
            entry => entry.Details is ExistingEmploymentRecordedV1
        );

        var boundary = await importer.PreviewAsync(
            new(Header + "riley,2024-03-01,PreviousHrSystem\n"),
            Token
        );
        Assert.Equal("import.employment-period-conflict", Assert.Single(boundary.Rows).Error);
        var later = await importer.PreviewAsync(
            new(Header + "riley,2024-03-02,PreviousHrSystem\n"),
            Token
        );
        Assert.Equal(BaselineImportAction.Create, Assert.Single(later.Rows).Action);

        var hires = scope.GetRequiredService<IConfirmedHireEmployment>();
        var hireSource = new ConfirmedHireSource(
            Guid.NewGuid(),
            new("Jordan Vale", null),
            new(2024, 2, 1)
        );
        var hire = await hires.RecordAsync(hireSource, jordan, Token);
        var hiringOverlap = await importer.PreviewAsync(new(Header + Second), Token);
        Assert.Null(hiringOverlap.Revision);
        Assert.Equal("import.employment-period-conflict", Assert.Single(hiringOverlap.Rows).Error);
        Assert.Equal(hire, await hires.FindAsync(hireSource.SourceId, Token));
    }

    [Fact]
    public async Task EmploymentImport_UnprivilegedOrOtherTenantRequest_CannotApply()
    {
        var (userId, organizationId, _, _) = await PrepareAsync();
        await using var ownerScope = fixture.Services(userId, organizationId);
        const string csv = Header + First;
        var preview = await ownerScope
            .GetRequiredService<IPersonnelEmploymentImport>()
            .PreviewAsync(new(csv), Token);
        Assert.NotNull(preview.Revision);

        await using var global = fixture.Services(userId, null);
        var other = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Other employment tenant", Token);
        await using var otherScope = fixture.Services(userId, other.Id);
        var importer = otherScope.GetRequiredService<IPersonnelEmploymentImport>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            importer.PreviewAsync(new(csv), Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            importer.ApplyAsync(new(csv, preview.Revision), Token)
        );
        await GrantAsync(otherScope, userId, PersonnelPermissions.Manage);
        var unavailable = await importer.PreviewAsync(new(csv), Token);
        Assert.Null(unavailable.Revision);
        Assert.Equal("import.relationship-person-missing", Assert.Single(unavailable.Rows).Error);

        const string otherCsv =
            "person_source_key_v1,display_name,contact_email\nriley,Other Riley,\n";
        var profiles = otherScope.GetRequiredService<IPersonnelBaselineImport>();
        var profilePreview = await profiles.PreviewAsync(new(otherCsv), Token);
        Assert.NotNull(profilePreview.Revision);
        await profiles.ApplyAsync(new(otherCsv, profilePreview.Revision), Token);
        Assert.NotNull((await importer.PreviewAsync(new(csv), Token)).Revision);
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            importer.ApplyAsync(new(csv, preview.Revision), Token)
        );
    }

    private async Task<(
        Guid UserId,
        Guid OrganizationId,
        string Riley,
        string Jordan
    )> PrepareAsync()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Verified employment import", Token);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        await GrantAsync(scope, owner.Id, PersonnelPermissions.Manage);
        const string csv =
            "person_source_key_v1,display_name,contact_email\n"
            + "riley,Riley Chen,\njordan,Jordan Vale,\n";
        var profiles = scope.GetRequiredService<IPersonnelBaselineImport>();
        var preview = await profiles.PreviewAsync(new(csv), Token);
        Assert.NotNull(preview.Revision);
        await profiles.ApplyAsync(new(csv, preview.Revision), Token);

        var people = await scope.GetRequiredService<IPeople>().ListAsync(Token);
        return (
            owner.Id,
            organization.Id,
            people.Single(person => person.DisplayName == "Riley Chen").Slug,
            people.Single(person => person.DisplayName == "Jordan Vale").Slug
        );
    }

    private static Task<BusinessPermissionGrant> GrantAsync(
        IServiceProvider scope,
        Guid userId,
        string permission
    ) =>
        scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(userId, new(permission, true, 0), Token);
}
