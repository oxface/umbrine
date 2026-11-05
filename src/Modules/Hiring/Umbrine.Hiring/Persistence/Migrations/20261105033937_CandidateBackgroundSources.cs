using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CandidateBackgroundSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "RecruiterNotes",
                schema: "hiring",
                table: "candidates",
                newName: "BackgroundNotes");

            migrationBuilder.AddColumn<string>(
                name: "BackgroundNotes",
                schema: "hiring",
                table: "considerations",
                type: "character varying(128000)",
                maxLength: 128000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "UsesCandidateBackgroundNotes",
                schema: "hiring",
                table: "considerations",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BackgroundNotes",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.DropColumn(
                name: "UsesCandidateBackgroundNotes",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.RenameColumn(
                name: "BackgroundNotes",
                schema: "hiring",
                table: "candidates",
                newName: "RecruiterNotes");
        }
    }
}
