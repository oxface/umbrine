using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ObjectiveCompletionReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "objective_claim_drafts",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ProgressKeys = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_claim_drafts", x => new { x.OrganizationId, x.ObjectiveId });
                    table.ForeignKey(
                        name: "FK_objective_claim_drafts_roadmap_objectives_OrganizationId_Ob~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "objective_review_records",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_review_records", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_objective_review_records_roadmap_objectives_OrganizationId_~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "objective_reviews",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    AssignmentVersion = table.Column<long>(type: "bigint", nullable: false),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApproverPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApproverName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AgreementRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    AgreedRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    CurrentSubmissionId = table.Column<Guid>(type: "uuid", nullable: true),
                    HasAgreedWork = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_reviews", x => new { x.OrganizationId, x.ObjectiveId });
                    table.ForeignKey(
                        name: "FK_objective_reviews_roadmap_objectives_OrganizationId_Objecti~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_objective_review_records_OrganizationId_ObjectiveId_Recorde~",
                schema: "growth",
                table: "objective_review_records",
                columns: new[] { "OrganizationId", "ObjectiveId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_objective_reviews_OrganizationId_ApproverUserId_ApproverPer~",
                schema: "growth",
                table: "objective_reviews",
                columns: new[] { "OrganizationId", "ApproverUserId", "ApproverPersonId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "objective_claim_drafts",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_review_records",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_reviews",
                schema: "growth");
        }
    }
}
