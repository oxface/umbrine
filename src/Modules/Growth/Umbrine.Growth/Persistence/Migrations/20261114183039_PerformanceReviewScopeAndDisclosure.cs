using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PerformanceReviewScopeAndDisclosure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<JsonDocument>(
                name: "Scope",
                schema: "growth",
                table: "review_submissions",
                type: "jsonb",
                nullable: false);

            migrationBuilder.AddColumn<Guid[]>(
                name: "DisclosedSubmissionIds",
                schema: "growth",
                table: "review_stages",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Scope",
                schema: "growth",
                table: "review_submissions");

            migrationBuilder.DropColumn(
                name: "DisclosedSubmissionIds",
                schema: "growth",
                table: "review_stages");
        }
    }
}
