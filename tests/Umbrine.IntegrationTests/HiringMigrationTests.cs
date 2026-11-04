using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class HiringMigrationTests(FoundationFixture fixture)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringMigration_PopulatedBusinessDocuments_PreservesValuesAndOrderingInRelationalRows(
        bool intermediateAlreadyApplied
    )
    {
        var token = TestContext.Current.CancellationToken;
        var databaseName = "umbrine_hiring_migration_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(fixture.SetupConnectionString);
        await admin.OpenAsync(token);
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin))
            await create.ExecuteNonQueryAsync(token);
        try
        {
            var organization = Guid.NewGuid();
            var criterionId = Guid.NewGuid();
            var openingId = Guid.NewGuid();
            var itemId = Guid.NewGuid();
            var personId = Guid.NewGuid();
            var exclusionId = Guid.NewGuid();
            await using var services = fixture.Services(Guid.NewGuid(), organization);
            var db = services.GetRequiredService<HiringDbContext>();
            db.Database.SetConnectionString(
                new NpgsqlConnectionStringBuilder(fixture.SetupConnectionString)
                {
                    Database = databaseName,
                }.ConnectionString
            );
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261104025549_OpeningInterviewBlueprints", token);
            var criterion = new CriterionDraft(
                "Testing",
                "Keep full evidence",
                [
                    new("expert", "Expert", "Design complete strategies"),
                    new("basic", "Basic", "Write focused tests"),
                ]
            );
            RatingScaleLevel[] defaults = [new("expert", "Expert"), new("basic", "Basic")];
            var opening = new OpeningDraft(
                "Engineer",
                "Opening description",
                "Opening notes",
                null,
                [new("testing", 1)],
                [
                    new("testing", "expert", OpeningPriority.High, "Preserve notes", false)
                    {
                        RevisionOverride = 1,
                    },
                ]
            );
            var blueprint = new OpeningBlueprintContent(
                "Plan",
                "Plan description",
                30,
                [
                    new("technical", "Technical", "Assess testing", "Engineer", 25, ["testing"]),
                    new("questions", "Candidate questions", "Clarify", "PM", 5, []),
                ]
            );
            var text = new InterviewContentText(
                "Retries",
                "Explain retries",
                "Backoff",
                "Durability",
                "Duplicate work",
                "Failure modes"
            )
            {
                EstimatedMinutes = 7,
                TechnologyContext = ".NET",
            };
            InterviewCriterionReference[] references =
            [
                new(
                    "testing",
                    1,
                    [
                        new(
                            "expert",
                            "Explains recovery boundaries",
                            "Crash before acknowledgement"
                        ),
                        new("basic", "Recognizes retries", "Transient errors"),
                    ]
                ),
            ];
            var content = new InterviewContentDraft(
                InterviewContentKind.Question,
                text,
                references
            );
            var exclusion = new InterviewContentProposal(text, references);
            InterviewerQualification[] qualifications =
            [
                new("testing", 1, "expert", new string('a', 64)) { TechnologyContext = ".NET" },
            ];
            var criterionJson = JsonSerializer.Serialize(criterion);
            var defaultsJson = JsonSerializer.Serialize(defaults);
            var openingJson = JsonSerializer.Serialize(opening);
            var blueprintJson = JsonSerializer.Serialize(blueprint);
            var contentJson = JsonSerializer.Serialize(content);
            var exclusionJson = JsonSerializer.Serialize(exclusion);
            var qualificationsJson = JsonSerializer.Serialize(qualifications);
            var now = DateTimeOffset.UtcNow;
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO hiring.criteria ("OrganizationId", "Id", "Slug", "Version", "DraftNumber")
                VALUES ({organization}, {criterionId}, 'testing', 1, 1);
                INSERT INTO hiring.criterion_revisions ("OrganizationId", "CriterionId", "Number", "Name", "ContentJson", "Context", "IsPublished")
                VALUES ({organization}, {criterionId}, 1, 'Testing', {criterionJson}::jsonb, 'Context', false);
                INSERT INTO hiring.criterion_defaults ("OrganizationId", "Version", "LevelsJson")
                VALUES ({organization}, 1, {defaultsJson}::jsonb);
                INSERT INTO hiring.openings ("OrganizationId", "Id", "Slug", "Version", "Name", "DraftJson")
                VALUES ({organization}, {openingId}, 'engineer', 1, 'Engineer', {openingJson}::jsonb);
                INSERT INTO hiring.opening_blueprints ("OrganizationId", "OpeningId", "Version", "Context", "SourceVersion", "ContentJson")
                VALUES ({organization}, {openingId}, 1, 'Plan notes', 'observed-source', {blueprintJson}::jsonb);
                INSERT INTO hiring.interview_content ("OrganizationId", "Id", "Slug", "Version", "DraftNumber", "IsArchived")
                VALUES ({organization}, {itemId}, 'retries', 1, 1, false);
                INSERT INTO hiring.interview_content_revisions ("OrganizationId", "ItemId", "Number", "Name", "ContentJson", "Context", "IsPublished")
                VALUES ({organization}, {itemId}, 1, 'Retries', {contentJson}::jsonb, 'Content notes', false);
                INSERT INTO hiring.interviewers ("OrganizationId", "PersonId", "PersonSlug", "Version", "IsAcceptingInterviews", "Notes", "Technologies", "Qualifications")
                VALUES ({organization}, {personId}, 'interviewer', 1, true, '', ARRAY['.NET'], {qualificationsJson}::jsonb);
                INSERT INTO hiring.interview_content_exclusions ("OrganizationId", "Id", "OwnerId", "ItemId", "ContentJson", "Reason", "CreatedAt")
                VALUES ({organization}, {exclusionId}, {personId}, {itemId}, {exclusionJson}::jsonb, 'Prefer another question', {now});
                """,
                token
            );
            if (intermediateAlreadyApplied)
            {
                await migrator.MigrateAsync("20261104065314_RelationalHiringState", token);
                Assert.Contains(
                    "20261104065314_RelationalHiringState",
                    await db.Database.GetAppliedMigrationsAsync(token)
                );
            }

            await migrator.MigrateAsync(cancellationToken: token);
            if (!intermediateAlreadyApplied)
            {
                // Exercise rollback/reapply only in this test's private database.
                await migrator.MigrateAsync("20261104025549_OpeningInterviewBlueprints", token);
                await migrator.MigrateAsync(cancellationToken: token);
            }

            var applied = await db.Database.GetAppliedMigrationsAsync(token);
            Assert.Contains("20261104065314_RelationalHiringState", applied);
            Assert.Contains("20261104070848_RelationalHiringState", applied);
            await AssertPayloadAsync(
                db,
                "CriterionRevisionRow",
                [organization, criterionId, 1],
                "Content",
                criterionJson,
                token
            );
            await AssertPayloadAsync(
                db,
                "CriterionDefaultsRow",
                [organization],
                "Levels",
                defaultsJson,
                token
            );
            await AssertPayloadAsync(
                db,
                "Opening",
                [organization, openingId],
                "Draft",
                openingJson,
                token
            );
            await AssertPayloadAsync(
                db,
                "OpeningBlueprint",
                [organization, openingId],
                "Content",
                blueprintJson,
                token
            );
            await AssertPayloadAsync(
                db,
                "InterviewContentRevisionRow",
                [organization, itemId, 1],
                "Content",
                contentJson,
                token
            );
            await AssertPayloadAsync(
                db,
                "InterviewerExpertise",
                [organization, personId],
                "Qualifications",
                qualificationsJson,
                token
            );
            await AssertPayloadAsync(
                db,
                "InterviewContentExclusionRow",
                [organization, exclusionId],
                "Content",
                exclusionJson,
                token
            );
        }
        finally
        {
            // This database is created by this test only; no shared fixture/developer database is downgraded.
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE \"{databaseName}\" WITH (FORCE)",
                admin
            );
            await drop.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    private static async Task AssertPayloadAsync(
        HiringDbContext db,
        string type,
        object[] key,
        string property,
        string expectedJson,
        CancellationToken cancellationToken
    )
    {
        var model = db.Model.GetEntityTypes().Single(x => x.ClrType.Name == type);
        var entity = await db.FindAsync(model.ClrType, key, cancellationToken);
        Assert.NotNull(entity);
        var (projectionType, method) = type switch
        {
            "CriterionRevisionRow" => ("Criteria.CriterionProjections", "ToDraft"),
            "CriterionDefaultsRow" => ("Criteria.CriterionProjections", "ToDetail"),
            "Opening" => ("Openings.OpeningProjections", "ToDraft"),
            "OpeningBlueprint" => ("Openings.Blueprints.BlueprintProjections", "ToContent"),
            "InterviewContentRevisionRow" => (
                "InterviewContent.InterviewContentProjections",
                "ToDraft"
            ),
            "InterviewerExpertise" => ("Interviewers.InterviewerProjections", "ToQualifications"),
            "InterviewContentExclusionRow" => (
                "InterviewContent.InterviewContentProjections",
                "ToProposal"
            ),
            _ => throw new InvalidOperationException("No migration projection for " + type),
        };
        var projector = typeof(HiringDbContext).Assembly.GetType(
            "Umbrine.Hiring." + projectionType
        )!;
        var project = projector.GetMethod(
            method,
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic,
            [model.ClrType]
        )!;
        var value = project.Invoke(null, [entity]);
        if (property == "Levels")
            value = value!.GetType().GetProperty("Levels")!.GetValue(value);
        Assert.Equal(expectedJson, JsonSerializer.Serialize(value));
    }
}
