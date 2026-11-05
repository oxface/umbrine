using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CandidateSharedSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CvText",
                schema: "hiring",
                table: "candidates",
                type: "character varying(250000)",
                maxLength: 250000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ExternalSystem",
                schema: "hiring",
                table: "candidates",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RecruiterNotes",
                schema: "hiring",
                table: "candidates",
                type: "character varying(128000)",
                maxLength: 128000,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CvText",
                schema: "hiring",
                table: "candidates");

            migrationBuilder.DropColumn(
                name: "ExternalSystem",
                schema: "hiring",
                table: "candidates");

            migrationBuilder.DropColumn(
                name: "RecruiterNotes",
                schema: "hiring",
                table: "candidates");
        }
    }
}
