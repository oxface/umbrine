using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PerformanceReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "performance_reviews",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PersonName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Reason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    IsPartial = table.Column<bool>(type: "boolean", nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CurrentPosition = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    TargetPosition = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ConsolidatorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CoordinatorUserIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    ActiveStage = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ConsolidationVersion = table.Column<long>(type: "bigint", nullable: false),
                    OverallConclusion = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ConsolidationInputStamp = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_reviews", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "review_consolidated_findings",
                schema: "growth",
                columns: table => new
                {
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Narrative = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    AssessedPointKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    DeferralReason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    LevelDecision = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_consolidated_findings", x => new { x.OrganizationId, x.ReviewId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_review_consolidated_findings_performance_reviews_Organizati~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_events",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_events", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_events_performance_reviews_OrganizationId_ReviewId",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_level_outcomes",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LevelLabel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    IsWithdrawn = table.Column<bool>(type: "boolean", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_level_outcomes", x => new { x.OrganizationId, x.ReviewId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_review_level_outcomes_performance_reviews_OrganizationId_Re~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_scope",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TargetLevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PointKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    Definition = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    Classification = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_scope", x => new { x.OrganizationId, x.ReviewId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_review_scope_performance_reviews_OrganizationId_ReviewId",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_stages",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    WasDisclosed = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_stages", x => new { x.OrganizationId, x.ReviewId, x.Key });
                    table.ForeignKey(
                        name: "FK_review_stages_performance_reviews_OrganizationId_ReviewId",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_participants",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    StageKey = table.Column<string>(type: "character varying(100)", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Required = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    NeedsRevision = table.Column<bool>(type: "boolean", nullable: false),
                    AfterDisclosure = table.Column<bool>(type: "boolean", nullable: false),
                    RequestedSkills = table.Column<string[]>(type: "text[]", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OverallConclusion = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_participants", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_participants_performance_reviews_OrganizationId_Revi~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_review_participants_review_stages_OrganizationId_ReviewId_S~",
                        columns: x => new { x.OrganizationId, x.ReviewId, x.StageKey },
                        principalSchema: "growth",
                        principalTable: "review_stages",
                        principalColumns: new[] { "OrganizationId", "ReviewId", "Key" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_draft_findings",
                schema: "growth",
                columns: table => new
                {
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Narrative = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    AssessedPointKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    DeferralReason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    LevelDecision = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_draft_findings", x => new { x.OrganizationId, x.ParticipantId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_review_draft_findings_review_participants_OrganizationId_Pa~",
                        columns: x => new { x.OrganizationId, x.ParticipantId },
                        principalSchema: "growth",
                        principalTable: "review_participants",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_submissions",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AfterDisclosure = table.Column<bool>(type: "boolean", nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_submissions", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_submissions_performance_reviews_OrganizationId_Revie~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_review_submissions_review_participants_OrganizationId_Parti~",
                        columns: x => new { x.OrganizationId, x.ParticipantId },
                        principalSchema: "growth",
                        principalTable: "review_participants",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_performance_reviews_OrganizationId_PersonId_State",
                schema: "growth",
                table: "performance_reviews",
                columns: new[] { "OrganizationId", "PersonId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_review_events_OrganizationId_ReviewId",
                schema: "growth",
                table: "review_events",
                columns: new[] { "OrganizationId", "ReviewId" });

            migrationBuilder.CreateIndex(
                name: "IX_review_level_outcomes_OrganizationId_PersonId_ConfirmedAt",
                schema: "growth",
                table: "review_level_outcomes",
                columns: new[] { "OrganizationId", "PersonId", "ConfirmedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_review_participants_OrganizationId_ReviewId_StageKey",
                schema: "growth",
                table: "review_participants",
                columns: new[] { "OrganizationId", "ReviewId", "StageKey" });

            migrationBuilder.CreateIndex(
                name: "IX_review_participants_OrganizationId_ReviewId_UserId",
                schema: "growth",
                table: "review_participants",
                columns: new[] { "OrganizationId", "ReviewId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_review_stages_OrganizationId_ReviewId_Position",
                schema: "growth",
                table: "review_stages",
                columns: new[] { "OrganizationId", "ReviewId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_review_submissions_OrganizationId_ParticipantId",
                schema: "growth",
                table: "review_submissions",
                columns: new[] { "OrganizationId", "ParticipantId" });

            migrationBuilder.CreateIndex(
                name: "IX_review_submissions_OrganizationId_ReviewId",
                schema: "growth",
                table: "review_submissions",
                columns: new[] { "OrganizationId", "ReviewId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "review_consolidated_findings",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_draft_findings",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_events",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_level_outcomes",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_scope",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_submissions",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_participants",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_stages",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "performance_reviews",
                schema: "growth");
        }
    }
}
