using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PracticalExperience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<JsonDocument>(
                name: "ExperienceConfirmation",
                schema: "growth",
                table: "review_draft_findings",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<JsonDocument>(
                name: "ExperienceConfirmation",
                schema: "growth",
                table: "review_consolidated_findings",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<JsonDocument>(
                name: "ExperiencePolicy",
                schema: "growth",
                table: "performance_reviews",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "confirmed_experience",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_confirmed_experience", x => new { x.OrganizationId, x.ReviewId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_confirmed_experience_performance_reviews_OrganizationId_Rev~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "experience_entries",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_experience_entries", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "experience_policies",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    ActiveMonthsPerXp = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_experience_policies", x => new { x.OrganizationId, x.Revision });
                });

            migrationBuilder.CreateIndex(
                name: "IX_confirmed_experience_OrganizationId_PersonId_SkillSlug_Conf~",
                schema: "growth",
                table: "confirmed_experience",
                columns: new[] { "OrganizationId", "PersonId", "SkillSlug", "ConfirmedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_experience_entries_OrganizationId_PersonId_IsArchived",
                schema: "growth",
                table: "experience_entries",
                columns: new[] { "OrganizationId", "PersonId", "IsArchived" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "confirmed_experience",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "experience_entries",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "experience_policies",
                schema: "growth");

            migrationBuilder.DropColumn(
                name: "ExperienceConfirmation",
                schema: "growth",
                table: "review_draft_findings");

            migrationBuilder.DropColumn(
                name: "ExperienceConfirmation",
                schema: "growth",
                table: "review_consolidated_findings");

            migrationBuilder.DropColumn(
                name: "ExperiencePolicy",
                schema: "growth",
                table: "performance_reviews");
        }
    }
}
