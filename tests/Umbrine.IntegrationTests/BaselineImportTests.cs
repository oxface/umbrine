using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class BaselineImportTests(FoundationFixture fixture)
{
    private const string PeopleHeader = "person_source_key_v1,display_name,contact_email\n";
    private const string StructureHeader = "structure_source_key_v1,kind,name,parent_source_key\n";
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ProfileImport_ValidatesAndMatchesSourceKeys_RecordsProfileAndImportedHistory()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var access = global.GetRequiredService<IOrganizationAccess>();
        var org = await access.CreateAsync("People CSV", Token);
        await using var scope = fixture.Services(owner.Id, org.Id);
        var service = scope.GetRequiredService<IPersonnelBaselineImport>();
        var people = scope.GetRequiredService<IPeople>();
        var grants = scope.GetRequiredService<IBusinessPermissions>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.PreviewAsync(new(PeopleHeader), Token)
        );
        await grants.ChangeAsync(owner.Id, new(PersonnelPermissions.Manage, true, 0), Token);

        var csv = PeopleHeader + "hr-1,\"Chen, Riley\",riley@example.test\nhr-2,Morgan Vale,\n";
        var invalid = await service.PreviewAsync(
            new(csv + "hr-3,Invalid,bad-email\nhr-2,Duplicate,\n"),
            Token
        );
        Assert.Null(invalid.Revision);
        Assert.Collection(
            invalid.Rows,
            row => Assert.Equal(BaselineImportAction.Create, row.Action),
            row => Assert.Equal(BaselineImportAction.Create, row.Action),
            row => Assert.Equal("personnel.profile.email-invalid", row.Error),
            row => Assert.Equal("import.source-key-duplicate", row.Error)
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            service.ApplyAsync(new(csv + "hr-3,Invalid,bad-email\n", ""), Token)
        );
        Assert.Empty(await people.ListAsync(Token));

        var initial = await service.PreviewAsync(new(csv), Token);
        Assert.NotNull(initial.Revision);
        Assert.Empty(await people.ListAsync(Token));
        await using (var applyScope = fixture.Services(owner.Id, org.Id))
        {
            var apply = applyScope.GetRequiredService<IPersonnelBaselineImport>();
            await apply.ApplyAsync(new(csv, initial.Revision), Token);
        }

        var created = await people.ListAsync(Token);
        var riley = created.Single(person => person.DisplayName == "Chen, Riley");
        var repeat = await service.PreviewAsync(new(csv), Token);
        Assert.All(repeat.Rows, row => Assert.Equal(BaselineImportAction.Unchanged, row.Action));

        var amended = PeopleHeader + "hr-1,Riley Chen,new@example.test\n";
        var update = await service.PreviewAsync(new(amended), Token);
        Assert.NotNull(update.Revision);
        Assert.Equal(BaselineImportAction.Update, Assert.Single(update.Rows).Action);
        await using (var applyScope = fixture.Services(owner.Id, org.Id))
        {
            var apply = applyScope.GetRequiredService<IPersonnelBaselineImport>();
            await apply.ApplyAsync(new(amended, update.Revision), Token);
        }

        var changed = await people.GetAsync(riley.Slug, Token);
        Assert.Equal(riley.Id, changed.Id);
        Assert.Equal(new("Riley Chen", "new@example.test"), changed.Recorded);
        Assert.Null(changed.LinkedAccount);
        Assert.Contains(
            await people.ListAsync(Token),
            person => person.DisplayName == "Morgan Vale"
        );
        var latest = (await people.HistoryAsync(riley.Slug, Token))[0];
        var entry = Assert.IsType<PersonProfileImportedV1>(latest.Details);
        Assert.Equal("hr-1", entry.SourceKey);
        Assert.Equal("Chen, Riley", entry.Before?.DisplayName);

        var manualUpdate = PeopleHeader + "hr-1,Riley C.,\n";
        var stale = await service.PreviewAsync(new(manualUpdate), Token);
        Assert.NotNull(stale.Revision);
        await people.SaveDraftAsync(
            riley.Slug,
            new(new("Manual draft", null), changed.Version),
            Token
        );
        await using var staleScope = fixture.Services(owner.Id, org.Id);
        var staleApply = staleScope.GetRequiredService<IPersonnelBaselineImport>();
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            staleApply.ApplyAsync(new(manualUpdate, stale.Revision), Token)
        );
        var blocked = await staleApply.PreviewAsync(new(manualUpdate), Token);
        Assert.Equal("import.person-unapplied-draft", Assert.Single(blocked.Rows).Error);

        var other = await access.CreateAsync("Separate people CSV", Token);
        await using var otherScope = fixture.Services(owner.Id, other.Id);
        await otherScope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(PersonnelPermissions.Manage, true, 0), Token);
        var otherImport = otherScope.GetRequiredService<IPersonnelBaselineImport>();
        var otherPreview = await otherImport.PreviewAsync(new(csv), Token);
        Assert.All(otherPreview.Rows, row => Assert.Equal(BaselineImportAction.Create, row.Action));
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            otherImport.ApplyAsync(new(csv, initial.Revision), Token)
        );
    }

    [Fact]
    public async Task StructureImport_ValidatesParentsAndStaleState_ImportsOwnedHierarchyAtomically()
    {
        var owner = await fixture.Account(Guid.NewGuid().ToString());
        await using var global = fixture.Services(owner.Id, null);
        var org = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Structure CSV", Token);
        await using var scope = fixture.Services(owner.Id, org.Id);
        var structure = scope.GetRequiredService<IOrganizationStructure>();
        var service = scope.GetRequiredService<IOrganizationStructureBaselineImport>();
        var invalid =
            StructureHeader
            + "division,BusinessUnit,Delivery,\nplatform,Department,Platform,unknown\n";
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            service.PreviewAsync(new(invalid), Token)
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner.Id, new(OrganizationStructurePermissions.Manage, true, 0), Token);

        var refused = await service.PreviewAsync(new(invalid), Token);
        Assert.Null(refused.Revision);
        Assert.Equal("import.structure-parent-missing", refused.Rows[1].Error);
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            service.ApplyAsync(new(invalid, ""), Token)
        );
        Assert.Empty((await structure.GetAsync(Token)).Definitions);

        var csv =
            StructureHeader
            + "division,BusinessUnit,Delivery,\nplatform,Department,Platform,division\nsite,Location,Kyiv,\n";
        var preview = await service.PreviewAsync(new(csv), Token);
        Assert.NotNull(preview.Revision);
        await structure.CreateAsync(
            new(StructureDefinitionKind.Department, "Finance", null, 0),
            Token
        );
        await Assert.ThrowsAsync<AccessConflictException>(() =>
            service.ApplyAsync(new(csv, preview.Revision), Token)
        );

        var refreshed = await service.PreviewAsync(new(csv), Token);
        Assert.NotNull(refreshed.Revision);
        await service.ApplyAsync(new(csv, refreshed.Revision), Token);
        var initial = await structure.GetAsync(Token);
        var parent = initial.Definitions.Single(item => item.Name == "Delivery");
        var child = initial.Definitions.Single(item => item.Name == "Platform");
        Assert.Equal(parent.Id, child.ParentId);
        Assert.Contains(initial.Definitions, item => item.Kind == StructureDefinitionKind.Location);

        var cycle = await service.PreviewAsync(
            new(StructureHeader + "division,BusinessUnit,Delivery,platform\n"),
            Token
        );
        Assert.Equal("organization.structure.parent-cycle", Assert.Single(cycle.Rows).Error);
        var correction = StructureHeader + "platform,Department,Platform Engineering,division\n";
        var update = await service.PreviewAsync(new(correction), Token);
        Assert.NotNull(update.Revision);
        Assert.Equal(BaselineImportAction.Update, Assert.Single(update.Rows).Action);
        await service.ApplyAsync(new(correction, update.Revision), Token);
        var current = await structure.GetAsync(Token);
        var updated = current.Definitions.Single(item => item.Id == child.Id);
        Assert.Equal("Platform Engineering", updated.Name);
        Assert.Equal(parent.Id, updated.ParentId);
        Assert.Equal(4, current.Definitions.Count);
        var repeat = await service.PreviewAsync(new(correction), Token);
        Assert.Equal(BaselineImportAction.Unchanged, Assert.Single(repeat.Rows).Action);
    }
}
