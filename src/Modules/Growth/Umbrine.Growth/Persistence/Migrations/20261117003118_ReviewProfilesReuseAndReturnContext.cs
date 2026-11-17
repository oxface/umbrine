using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReviewProfilesReuseAndReturnContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentPosition",
                schema: "growth",
                table: "performance_reviews");

            migrationBuilder.DropColumn(
                name: "TargetPosition",
                schema: "growth",
                table: "performance_reviews");

            migrationBuilder.AddColumn<Guid[]>(
                name: "ParticipantIds",
                schema: "growth",
                table: "review_events",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.AddColumn<string[]>(
                name: "SkillSlugs",
                schema: "growth",
                table: "review_events",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<int>(
                name: "Basis",
                schema: "growth",
                table: "review_draft_findings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "PriorSourceId",
                schema: "growth",
                table: "review_draft_findings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Basis",
                schema: "growth",
                table: "review_consolidated_findings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "PriorSourceId",
                schema: "growth",
                table: "review_consolidated_findings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<JsonDocument>(
                name: "CurrentProfile",
                schema: "growth",
                table: "performance_reviews",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<JsonDocument>(
                name: "TargetProfile",
                schema: "growth",
                table: "performance_reviews",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ParticipantIds",
                schema: "growth",
                table: "review_events");

            migrationBuilder.DropColumn(
                name: "SkillSlugs",
                schema: "growth",
                table: "review_events");

            migrationBuilder.DropColumn(
                name: "Basis",
                schema: "growth",
                table: "review_draft_findings");

            migrationBuilder.DropColumn(
                name: "PriorSourceId",
                schema: "growth",
                table: "review_draft_findings");

            migrationBuilder.DropColumn(
                name: "Basis",
                schema: "growth",
                table: "review_consolidated_findings");

            migrationBuilder.DropColumn(
                name: "PriorSourceId",
                schema: "growth",
                table: "review_consolidated_findings");

            migrationBuilder.DropColumn(
                name: "CurrentProfile",
                schema: "growth",
                table: "performance_reviews");

            migrationBuilder.DropColumn(
                name: "TargetProfile",
                schema: "growth",
                table: "performance_reviews");

            migrationBuilder.AddColumn<string>(
                name: "CurrentPosition",
                schema: "growth",
                table: "performance_reviews",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TargetPosition",
                schema: "growth",
                table: "performance_reviews",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");
        }
    }
}
