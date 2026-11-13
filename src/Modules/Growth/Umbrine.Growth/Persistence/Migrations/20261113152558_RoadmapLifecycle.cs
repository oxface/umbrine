using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoadmapLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_roadmaps_OrganizationId_PersonId",
                schema: "growth",
                table: "roadmaps");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClosedAt",
                schema: "growth",
                table: "roadmaps",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                schema: "growth",
                table: "roadmaps",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.AddColumn<string>(
                name: "State",
                schema: "growth",
                table: "roadmaps",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<string>(
                name: "Title",
                schema: "growth",
                table: "roadmaps",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_roadmaps_OrganizationId_PersonId",
                schema: "growth",
                table: "roadmaps",
                columns: new[] { "OrganizationId", "PersonId" },
                unique: true,
                filter: "\"State\" = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_roadmaps_OrganizationId_PersonId_Id",
                schema: "growth",
                table: "roadmaps",
                columns: new[] { "OrganizationId", "PersonId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_roadmaps_OrganizationId_PersonId",
                schema: "growth",
                table: "roadmaps");

            migrationBuilder.DropIndex(
                name: "IX_roadmaps_OrganizationId_PersonId_Id",
                schema: "growth",
                table: "roadmaps");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                schema: "growth",
                table: "roadmaps");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                schema: "growth",
                table: "roadmaps");

            migrationBuilder.DropColumn(
                name: "State",
                schema: "growth",
                table: "roadmaps");

            migrationBuilder.DropColumn(
                name: "Title",
                schema: "growth",
                table: "roadmaps");

            migrationBuilder.CreateIndex(
                name: "IX_roadmaps_OrganizationId_PersonId",
                schema: "growth",
                table: "roadmaps",
                columns: new[] { "OrganizationId", "PersonId" },
                unique: true);
        }
    }
}
