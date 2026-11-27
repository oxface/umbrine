using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class GrowthAndPersonnelMigrationTests(FoundationFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EditableStateMigration_PopulatedDocuments_PreservesValuesOrderAndTenantIsolation(
        bool experience
    )
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var databaseName = "umbrine_editable_migration_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(fixture.SetupConnectionString);
        await admin.OpenAsync(cancellationToken);
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin))
            await create.ExecuteNonQueryAsync(cancellationToken);
        try
        {
            var organization = Guid.NewGuid();
            var id = Guid.NewGuid();
            var personId = Guid.NewGuid();
            var connectionString = new NpgsqlConnectionStringBuilder(fixture.SetupConnectionString)
            {
                Database = databaseName,
            }.ConnectionString;
            await using var services = fixture.Services(Guid.NewGuid(), organization);
            DbContext db = experience
                ? services.GetRequiredService<GrowthDbContext>()
                : services.GetRequiredService<PersonnelDbContext>();
            db.Database.SetConnectionString(connectionString);
            var migrator = db.GetService<IMigrator>();
            var previous = experience
                ? "20261117095453_ReviewCoverage"
                : "20261117003115_RoleProfileAssignments";
            await migrator.MigrateAsync(previous, cancellationToken);
            var content = new ExperienceDraft(
                "Delivery",
                "Preserve context",
                new(2025, 1, 2),
                new(2025, 6, 29),
                "Weekly",
                "Implementation",
                [new("second", "Second skill", 2.125m), new("first", "First skill", 3.5m)],
                [
                    new("Second", null, "Supplied text"),
                    new("First", "https://example.test/proof", ""),
                ]
            );
            PersonJobProfileAssignment[] assignments =
            [
                new(
                    Guid.NewGuid(),
                    new("profile-second", 3, "Second profile"),
                    "Engineer",
                    "Senior",
                    new(2025, 3, 2),
                    null
                ),
                new(
                    Guid.NewGuid(),
                    new("profile-first", 1, "First profile"),
                    "Analyst",
                    "Junior",
                    new(2024, 1, 2),
                    new(2025, 3, 1)
                ),
            ];
            if (experience)
            {
                var firstSkill = Guid.NewGuid();
                var secondSkill = Guid.NewGuid();
                var json = JsonSerializer.Serialize(content);
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"""
                    INSERT INTO growth.skills ("OrganizationId", "Id", "Slug", "Version", "IsArchived")
                    VALUES ({organization}, {firstSkill}, 'first', 1, false), ({organization}, {secondSkill}, 'second', 1, true);
                    INSERT INTO growth.experience_entries ("OrganizationId", "Id", "PersonId", "Version", "IsArchived", "Title", "Content")
                    VALUES ({organization}, {id}, {personId}, 7, true, 'Delivery', {json}::jsonb);
                    """,
                    cancellationToken
                );
            }
            else
            {
                var json = JsonSerializer.Serialize(assignments);
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"""
                    INSERT INTO personnel.people ("OrganizationId", "Id", "Slug", "DraftName", "RecordedName", "Version", "ResponsibleHrUserIds", "RoleAssignments")
                    VALUES ({organization}, {id}, 'person', 'Person', 'Person', 7, ARRAY[]::uuid[], {json}::jsonb);
                    """,
                    cancellationToken
                );
            }

            await migrator.MigrateAsync(cancellationToken: cancellationToken);
            await AssertProjectionAsync(
                db,
                experience,
                organization,
                id,
                content,
                assignments,
                cancellationToken
            );
            db.ChangeTracker.Clear();
            // Downgrade/reapply only this test's disposable database; both directions must preserve populated records.
            await migrator.MigrateAsync(previous, cancellationToken);
            await migrator.MigrateAsync(cancellationToken: cancellationToken);
            await AssertProjectionAsync(
                db,
                experience,
                organization,
                id,
                content,
                assignments,
                cancellationToken
            );
            Assert.False(db.Database.HasPendingModelChanges());

            await using var outsider = fixture.Services(Guid.NewGuid(), Guid.NewGuid());
            DbContext otherDb = experience
                ? outsider.GetRequiredService<GrowthDbContext>()
                : outsider.GetRequiredService<PersonnelDbContext>();
            otherDb.Database.SetConnectionString(connectionString);
            var rowType = db
                .Model.GetEntityTypes()
                .Single(x => x.ClrType.Name == (experience ? "ExperienceRow" : "PersonRow"))
                .ClrType;
            Assert.Null(await otherDb.FindAsync(rowType, [organization, id], cancellationToken));
        }
        finally
        {
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE \"{databaseName}\" WITH (FORCE)",
                admin
            );
            await drop.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Unit_ReviewNotificationMigration_PreparationReadAndDeliveryStateSurvivesUpgrade()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var databaseName = "umbrine_notice_migration_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(fixture.SetupConnectionString);
        await admin.OpenAsync(cancellationToken);
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin))
            await create.ExecuteNonQueryAsync(cancellationToken);

        try
        {
            var organization = Guid.NewGuid();
            var recipient = Guid.NewGuid();
            var subject = Guid.NewGuid();
            await using var services = fixture.Services(recipient, organization);
            var db = services.GetRequiredService<GrowthDbContext>();
            db.Database.SetConnectionString(
                new NpgsqlConnectionStringBuilder(fixture.SetupConnectionString)
                {
                    Database = databaseName,
                }.ConnectionString
            );
            var migrator = db.GetService<IMigrator>();
            const string previous = "20261127113026_ReviewPreparationReceipts";
            await migrator.MigrateAsync(previous, cancellationToken);
            var readAt = new DateTimeOffset(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);
            var sentAt = readAt.AddMinutes(5);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO growth.review_preparation_receipts
                    ("OrganizationId", "RecipientId", "PersonId", "TargetOn", "ReadAt", "EmailedAt")
                VALUES ({organization}, {recipient}, {subject}, DATE '2026-11-26', {readAt}, {sentAt});
                """,
                cancellationToken
            );

            await migrator.MigrateAsync(cancellationToken: cancellationToken);
            var retained = await db
                .Database.SqlQuery<long>(
                    $"""
                    SELECT count(*) AS "Value" FROM growth.review_notification_receipts
                    WHERE "OrganizationId" = {organization} AND "RecipientId" = {recipient}
                      AND "SubjectId" = {subject} AND "Kind" = 'review-preparation'
                      AND "Occurrence" = '20261126' AND "ReadAt" = {readAt} AND "EmailedAt" = {sentAt}
                    """
                )
                .SingleAsync(cancellationToken);
            Assert.Equal(1L, retained);
            Assert.False(db.Database.HasPendingModelChanges());
        }
        finally
        {
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE \"{databaseName}\" WITH (FORCE)",
                admin
            );
            await drop.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Unit_PersonnelNotificationMigration_LeaveReadAndDeliveryStateSurvivesUpgrade()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var databaseName = "umbrine_personnel_notice_migration_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(fixture.SetupConnectionString);
        await admin.OpenAsync(cancellationToken);
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin))
            await create.ExecuteNonQueryAsync(cancellationToken);

        try
        {
            var organization = Guid.NewGuid();
            var recipient = Guid.NewGuid();
            var person = Guid.NewGuid();
            var subject = Guid.NewGuid();
            await using var services = fixture.Services(recipient, organization);
            var db = services.GetRequiredService<PersonnelDbContext>();
            db.Database.SetConnectionString(
                new NpgsqlConnectionStringBuilder(fixture.SetupConnectionString)
                {
                    Database = databaseName,
                }.ConnectionString
            );
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(
                "20261127154142_PlannedLeaveNotifications",
                cancellationToken
            );
            var readAt = new DateTimeOffset(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);
            var sentAt = readAt.AddMinutes(5);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO personnel.people ("OrganizationId", "Id", "Slug", "DraftName", "RecordedName", "Version", "ResponsibleHrUserIds")
                VALUES ({organization}, {person}, 'person', 'Person', 'Person', 1, ARRAY[]::uuid[]);
                INSERT INTO personnel.absences
                    ("OrganizationId", "Id", "PersonId", "ApproverUserIds", "ApprovedUserIds", "IsPaid", "Kind", "Status", "Version", "StartOn", "EndOn")
                VALUES ({organization}, {subject}, {person}, ARRAY[]::uuid[], ARRAY[]::uuid[], true, 1, 1, 1, DATE '2026-11-26', DATE '2026-11-26');
                INSERT INTO personnel.leave_notification_receipts
                    ("OrganizationId", "RecipientId", "AbsenceId", "Kind", "Occurrence", "ReadAt", "EmailedAt")
                VALUES ({organization}, {recipient}, {subject}, 'ApprovalRequested', 1, {readAt}, {sentAt});
                """,
                cancellationToken
            );
            await migrator.MigrateAsync(cancellationToken: cancellationToken);
            var count = await db
                .Database.SqlQuery<long>(
                    $"""
                    SELECT count(*) AS "Value" FROM personnel.workflow_notification_receipts
                    WHERE "OrganizationId" = {organization} AND "RecipientId" = {recipient}
                      AND "SubjectId" = {subject} AND "Kind" = 'ApprovalRequested'
                      AND "Occurrence" = 1 AND "ReadAt" = {readAt} AND "EmailedAt" = {sentAt}
                    """
                )
                .SingleAsync(cancellationToken);
            Assert.Equal(1L, count);
            Assert.False(db.Database.HasPendingModelChanges());
        }
        finally
        {
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE \"{databaseName}\" WITH (FORCE)",
                admin
            );
            await drop.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    private static async Task AssertProjectionAsync(
        DbContext db,
        bool experience,
        Guid organization,
        Guid id,
        ExperienceDraft content,
        PersonJobProfileAssignment[] assignments,
        CancellationToken cancellationToken
    )
    {
        var rowType = db
            .Model.GetEntityTypes()
            .Single(x => x.ClrType.Name == (experience ? "ExperienceRow" : "PersonRow"))
            .ClrType;
        var row = await db.FindAsync(rowType, [organization, id], cancellationToken);
        Assert.NotNull(row);
        Assert.Equal(7L, rowType.GetProperty("Version")!.GetValue(row));
        if (experience)
        {
            Assert.Equal(true, rowType.GetProperty("IsArchived")!.GetValue(row));
            var projection = typeof(GrowthDbContext)
                .Assembly.GetType("Umbrine.Growth.Experience.ExperienceProjections")!
                .GetMethod("ToDraft", BindingFlags.Static | BindingFlags.NonPublic)!;
            var result = (ExperienceDraft)projection.Invoke(null, [row])!;
            Assert.Equal(content.Title, result.Title);
            Assert.Equal(content.Context, result.Context);
            Assert.Equal(content.StartsOn, result.StartsOn);
            Assert.Equal(content.EndsOn, result.EndsOn);
            Assert.Equal(content.Frequency, result.Frequency);
            Assert.Equal(content.Responsibilities, result.Responsibilities);
            Assert.Equal<ExperienceSkill>(content.Skills, result.Skills);
            Assert.Equal<RoadmapEvidence>(content.Evidence, result.Evidence);
        }
        else
        {
            var projection = typeof(PersonnelDbContext)
                .Assembly.GetType("Umbrine.Personnel.People")!
                .GetMethod("Roles", BindingFlags.Static | BindingFlags.NonPublic)!;
            var result = (PersonJobProfileAssignments)projection.Invoke(null, [row])!;
            Assert.Equal<PersonJobProfileAssignment>(assignments, result.Assignments);
        }
    }
}
