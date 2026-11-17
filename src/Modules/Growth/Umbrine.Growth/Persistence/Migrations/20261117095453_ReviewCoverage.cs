using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReviewCoverage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<JsonDocument>(
                name: "CoverageSource",
                schema: "growth",
                table: "review_draft_conversations",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "review_coverage_reports",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_coverage_reports", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_coverage_reports_performance_reviews_OrganizationId_~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_review_coverage_reports_OrganizationId_ReviewId",
                schema: "growth",
                table: "review_coverage_reports",
                columns: new[] { "OrganizationId", "ReviewId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "review_coverage_reports",
                schema: "growth");

            migrationBuilder.DropColumn(
                name: "CoverageSource",
                schema: "growth",
                table: "review_draft_conversations");
        }
    }
}
