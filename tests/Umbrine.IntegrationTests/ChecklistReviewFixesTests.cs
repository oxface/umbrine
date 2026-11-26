using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class ChecklistReviewFixesTests(FoundationFixture fixture)
{
    [Fact]
    public async Task ChecklistPresets_RevisedActivities_PersistOrderWithoutChangingExistingCases()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var seed = await PrepareAsync(cancellationToken);
        await using var first = fixture.Services(seed.UserId, seed.Organization.Id);
        var onboarding = first.GetRequiredService<IOnboarding>();
        var draft = (
            await onboarding.CreateDraftAsync(
                seed.Employment.PersonSlug,
                new(seed.Employment.Id, seed.Preset.Id, seed.Preset.Version),
                cancellationToken
            )
        ).Case!;
        var updated = await onboarding.RevisePresetAsync(
            seed.Preset.Id,
            new(
                "Updated preset",
                [
                    new("Second", 2, ChecklistActivityKind.External),
                    new("First", -2, ChecklistActivityKind.DirectManager),
                ],
                seed.Preset.Version
            ),
            cancellationToken
        );

        await using var reopened = fixture.Services(seed.UserId, seed.Organization.Id);
        var reader = reopened.GetRequiredService<IOnboarding>();
        var preset = Assert.Single(await reader.ListPresetsAsync(cancellationToken));
        Assert.Equal(updated.Version, preset.Version);
        Assert.Equal<string>(
            ["Second", "First"],
            preset.Activities.Select(activity => activity.Title)
        );
        Assert.Equal(
            new[] { 2, -2 },
            preset.Activities.Select(activity => activity.WorkingDayOffset)
        );
        Assert.Equal(
            draft.Activities,
            (await reader.GetAsync(seed.Employment.PersonSlug, cancellationToken)).Case!.Activities
        );
    }

    [Fact]
    public async Task ChecklistCases_DraftRevision_PreservesPriorActivityDetailsAndRejectsStaleWrites()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var seed = await PrepareAsync(cancellationToken);
        await using var first = fixture.Services(seed.UserId, seed.Organization.Id);
        var onboarding = first.GetRequiredService<IOnboarding>();
        var slug = seed.Employment.PersonSlug;
        var draft = (
            await onboarding.CreateDraftAsync(
                slug,
                new(seed.Employment.Id, seed.Preset.Id, seed.Preset.Version),
                cancellationToken
            )
        ).Case!;
        var revised = (
            await onboarding.ReviseDraftAsync(
                slug,
                new(
                    draft.Version,
                    [
                        new(
                            draft.Activities[0].Id,
                            "Revised handover",
                            ChecklistActivityKind.DirectManager,
                            seed.UserId,
                            draft.AnchorOn.AddDays(2)
                        ),
                    ]
                ),
                cancellationToken
            )
        ).Case!;
        var revision = Assert.Single(
            revised.History,
            entry => entry.Action == "onboarding.draft-revised"
        );
        Assert.Equal(draft.Activities, revision.ActivitiesBefore);
        Assert.Equal(revised.Activities, revision.ActivitiesAfter);
        Assert.Equal(seed.UserId.ToString("D"), revision.ActorId);
        Assert.Equal(
            draft.Activities,
            Assert
                .Single(revised.History, entry => entry.Action == "onboarding.draft-created")
                .ActivitiesAfter
        );

        await using var stale = fixture.Services(seed.UserId, seed.Organization.Id);
        var otherCoordinator = stale.GetRequiredService<IOnboarding>();
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            otherCoordinator.ReviseDraftAsync(
                slug,
                new(
                    draft.Version,
                    draft
                        .Activities.Select(activity => new ChecklistActivityInput(
                            activity.Id,
                            activity.Title,
                            activity.Kind,
                            activity.AssigneeId,
                            activity.DueOn
                        ))
                        .ToArray()
                ),
                cancellationToken
            )
        );

        await using var reopened = fixture.Services(seed.UserId, seed.Organization.Id);
        var saved = (
            await reopened.GetRequiredService<IOnboarding>().GetAsync(slug, cancellationToken)
        ).Case!;
        Assert.Equal(revised.Activities, saved.Activities);
        Assert.Single(saved.History, entry => entry.Action == "onboarding.draft-revised");
        Assert.Equal(
            draft.Activities,
            Assert
                .Single(saved.History, entry => entry.Action == "onboarding.draft-revised")
                .ActivitiesBefore
        );
    }

    [Fact]
    public async Task Onboarding_Rehire_LeavesEarlierCaseReadableAndClosable()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var seed = await PrepareAsync(cancellationToken);
        var slug = seed.Employment.PersonSlug;
        await using var scope = fixture.Services(seed.UserId, seed.Organization.Id);
        var onboarding = scope.GetRequiredService<IOnboarding>();
        var draft = (
            await onboarding.CreateDraftAsync(
                slug,
                new(seed.Employment.Id, seed.Preset.Id, seed.Preset.Version),
                cancellationToken
            )
        ).Case!;
        var revised = (
            await onboarding.ReviseDraftAsync(
                slug,
                new(
                    draft.Version,
                    draft
                        .Activities.Select(activity => new ChecklistActivityInput(
                            activity.Id,
                            activity.Title,
                            activity.Kind,
                            seed.UserId,
                            activity.DueOn
                        ))
                        .ToArray()
                ),
                cancellationToken
            )
        ).Case!;
        await onboarding.StartAsync(slug, new(revised.Version), cancellationToken);
        await scope
            .GetRequiredService<IPersonEmployment>()
            .RecordEndAsync(
                slug,
                seed.Employment.Id,
                new(seed.Employment.StartOn.AddDays(30), DepartureReason.Resignation, null),
                cancellationToken
            );
        var later = await scope
            .GetRequiredService<IConfirmedHireEmployment>()
            .RecordAsync(
                new(
                    Guid.NewGuid(),
                    new("Returning colleague", null),
                    seed.Employment.StartOn.AddDays(60)
                ),
                slug,
                cancellationToken
            );
        var latest = (
            await onboarding.CreateDraftAsync(
                slug,
                new(later.Id, seed.Preset.Id, seed.Preset.Version),
                cancellationToken,
                later.Id
            )
        ).Case!;

        using var client = fixture.Client(seed.Subject);
        var route =
            $"/api/organizations/{seed.Organization.Slug}/personnel/people/{slug}/onboarding?periodId={seed.Employment.Id:D}";
        var old = (await client.GetFromJsonAsync<ChecklistWorkspace>(route, cancellationToken))!;
        Assert.Equal(draft.Id, old.Case!.Id);
        Assert.Equal(seed.Employment.Id, old.Employment!.Id);
        var inbox = scope.GetRequiredService<IOnboardingInbox>();
        foreach (var activity in old.Case.Activities)
            await inbox.ConfirmExternalAsync(activity.Id, cancellationToken);
        var complete = (
            await onboarding.GetAsync(slug, cancellationToken, seed.Employment.Id)
        ).Case!;
        var closed = (
            await onboarding.CloseAsync(
                slug,
                new(complete.Version),
                cancellationToken,
                seed.Employment.Id
            )
        ).Case!;
        Assert.Equal(ChecklistState.Closed, closed.State);
        Assert.Equal(latest.Id, (await onboarding.GetAsync(slug, cancellationToken)).Case!.Id);
        Assert.Empty(await inbox.ListAsync(cancellationToken));

        var assistant = scope.GetRequiredService<IChecklistDraftAssistant>();
        Assert.Null(
            (
                await assistant.GetAsync(
                    slug,
                    ChecklistPurpose.Onboarding,
                    later.Id,
                    cancellationToken
                )
            ).Conversation
        );
        await Assert.ThrowsAsync<PersonnelConflictException>(() =>
            assistant.GetAsync(
                slug,
                ChecklistPurpose.Onboarding,
                seed.Employment.Id,
                cancellationToken
            )
        );
    }

    [Fact]
    public async Task ChecklistPresetMigration_PopulatedPreset_PreservesActivitiesOrderAndTenantKeys()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var database = "umbrine_checklist_migration_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(fixture.SetupConnectionString);
        await admin.OpenAsync(cancellationToken);
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", admin))
            await create.ExecuteNonQueryAsync(cancellationToken);
        try
        {
            var organization = Guid.NewGuid();
            var otherOrganization = Guid.NewGuid();
            var preset = Guid.NewGuid();
            await using var scope = fixture.Services(Guid.NewGuid(), organization);
            var db = scope.GetRequiredService<PersonnelDbContext>();
            db.Database.SetConnectionString(
                new NpgsqlConnectionStringBuilder(fixture.SetupConnectionString)
                {
                    Database = database,
                }.ConnectionString
            );
            await db.GetService<IMigrator>()
                .MigrateAsync("20261125084645_TechnologyExperience", cancellationToken);
            var activities = JsonSerializer.Serialize(
                new[]
                {
                    new ChecklistPresetActivity("Second", 2, ChecklistActivityKind.External),
                    new ChecklistPresetActivity("First", -1, ChecklistActivityKind.DirectManager),
                }
            );
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO personnel.onboarding_presets ("OrganizationId", "Id", "Version", "Name", "Activities", "Purpose")
                VALUES ({organization}, {preset}, 4, 'First tenant', {activities}::jsonb, 1),
                       ({otherOrganization}, {preset}, 7, 'Second tenant', {activities}::jsonb, 1);
                """,
                cancellationToken
            );
            await db.Database.MigrateAsync(cancellationToken);
            var rows = await db
                .Database.SqlQueryRaw<string>(
                    """
                    SELECT "Title" AS "Value" FROM personnel.checklist_preset_activities ORDER BY "OrganizationId", "Position"
                    """
                )
                .ToArrayAsync(cancellationToken);
            Assert.Equal<string>(["Second", "First", "Second", "First"], rows);
            var kinds = await db
                .Database.SqlQueryRaw<int>(
                    """
                    SELECT "Kind" AS "Value" FROM personnel.checklist_preset_activities ORDER BY "OrganizationId", "Position"
                    """
                )
                .ToArrayAsync(cancellationToken);
            Assert.Equal<int>([1, 2, 1, 2], kinds);
            var offsets = await db
                .Database.SqlQueryRaw<int>(
                    """
                    SELECT "WorkingDayOffset" AS "Value" FROM personnel.checklist_preset_activities ORDER BY "OrganizationId", "Position"
                    """
                )
                .ToArrayAsync(cancellationToken);
            Assert.Equal<int>([2, -1, 2, -1], offsets);
            var count = await db
                .Database.SqlQuery<Guid>(
                    $"""
                    SELECT "OrganizationId" AS "Value" FROM personnel.checklist_preset_activities WHERE "PresetId" = {preset}
                    """
                )
                .ToArrayAsync(cancellationToken);
            Assert.Equal(2, count.Count(id => id == organization));
            Assert.Equal(2, count.Count(id => id == otherOrganization));
        }
        finally
        {
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE \"{database}\" WITH (FORCE)",
                admin
            );
            await drop.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private async Task<Seed> PrepareAsync(CancellationToken cancellationToken)
    {
        var subject = Guid.NewGuid().ToString();
        var owner = await fixture.Account(subject);
        await using var global = fixture.Services(owner.Id, null);
        var organization = await global
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Checklist review fixes", cancellationToken);
        await using var scope = fixture.Services(owner.Id, organization.Id);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        foreach (
            var permission in new[]
            {
                PersonnelPermissions.Manage,
                PersonnelPermissions.AssignHr,
                OnboardingPermissions.Manage,
                OnboardingPermissions.MaintainPresets,
                OffboardingPermissions.Manage,
            }
        )
            await permissions.ChangeAsync(owner.Id, new(permission, true, 0), cancellationToken);
        var employment = await scope
            .GetRequiredService<IConfirmedHireEmployment>()
            .RecordAsync(
                new(Guid.NewGuid(), new("Riley Morgan", null), new(2026, 1, 5)),
                null,
                cancellationToken
            );
        var people = scope.GetRequiredService<IPeople>();
        var person = await people.GetAsync(employment.PersonSlug, cancellationToken);
        await people.ChangeResponsibleHrAsync(
            person.Slug,
            new(owner.Id, true, person.Version),
            cancellationToken
        );
        var preset = await scope
            .GetRequiredService<IOnboarding>()
            .CreatePresetAsync(
                new(
                    "Starter",
                    [
                        new("Prepare laptop", -1, ChecklistActivityKind.External),
                        new("Prepare agenda", 0, ChecklistActivityKind.External),
                    ],
                    0
                ),
                cancellationToken
            );
        return new(owner.Id, subject, organization, employment, preset);
    }

    private sealed record Seed(
        Guid UserId,
        string Subject,
        OrganizationSummary Organization,
        EmploymentPeriod Employment,
        ChecklistPreset Preset
    );
}
