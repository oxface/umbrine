using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GrowthReviewWorkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_planning_draft_conversations_OrganizationId_OwnerId_Roadmap~",
                schema: "growth",
                table: "planning_draft_conversations");

            migrationBuilder.AddColumn<Guid>(
                name: "PendingCancellationId",
                schema: "growth",
                table: "roadmap_objectives",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProfileSlug",
                schema: "growth",
                table: "planning_draft_conversations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "historical_baselines",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentVersion = table.Column<long>(type: "bigint", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonName = table.Column<string>(type: "text", nullable: false),
                    RequestedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceSkillKey = table.Column<string>(type: "text", nullable: false),
                    SourceName = table.Column<string>(type: "text", nullable: false),
                    AssessedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    SourceSkillName = table.Column<string>(type: "text", nullable: false),
                    SourceRating = table.Column<string>(type: "text", nullable: false),
                    EvidenceJson = table.Column<string>(type: "jsonb", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    SkillSlug = table.Column<string>(type: "text", nullable: true),
                    SkillName = table.Column<string>(type: "text", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: true),
                    LevelKey = table.Column<string>(type: "text", nullable: true),
                    LevelLabel = table.Column<string>(type: "text", nullable: true),
                    ConfirmedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ConfirmedByName = table.Column<string>(type: "text", nullable: true),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historical_baselines", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_historical_baselines_historical_assessments_OrganizationId_~",
                        columns: x => new { x.OrganizationId, x.AssessmentId },
                        principalSchema: "growth",
                        principalTable: "historical_assessments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_planning_draft_conversations_OrganizationId_OwnerId_Roadmap~",
                schema: "growth",
                table: "planning_draft_conversations",
                columns: new[] { "OrganizationId", "OwnerId", "RoadmapId", "SkillSlug", "ProfileSlug", "Kind", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_historical_baselines_OrganizationId_AssessmentId_SourceSki~1",
                schema: "growth",
                table: "historical_baselines",
                columns: new[] { "OrganizationId", "AssessmentId", "SourceSkillKey", "AssessmentVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_historical_baselines_OrganizationId_AssessmentId_SourceSkil~",
                schema: "growth",
                table: "historical_baselines",
                columns: new[] { "OrganizationId", "AssessmentId", "SourceSkillKey" },
                unique: true,
                filter: "\"ConfirmedAt\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_historical_baselines_OrganizationId_PersonId_ConfirmedAt",
                schema: "growth",
                table: "historical_baselines",
                columns: new[] { "OrganizationId", "PersonId", "ConfirmedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "historical_baselines",
                schema: "growth");

            migrationBuilder.DropIndex(
                name: "IX_planning_draft_conversations_OrganizationId_OwnerId_Roadmap~",
                schema: "growth",
                table: "planning_draft_conversations");

            migrationBuilder.DropColumn(
                name: "PendingCancellationId",
                schema: "growth",
                table: "roadmap_objectives");

            migrationBuilder.DropColumn(
                name: "ProfileSlug",
                schema: "growth",
                table: "planning_draft_conversations");

            migrationBuilder.CreateIndex(
                name: "IX_planning_draft_conversations_OrganizationId_OwnerId_Roadmap~",
                schema: "growth",
                table: "planning_draft_conversations",
                columns: new[] { "OrganizationId", "OwnerId", "RoadmapId", "SkillSlug", "Kind", "UpdatedAt" });
        }
    }
}
