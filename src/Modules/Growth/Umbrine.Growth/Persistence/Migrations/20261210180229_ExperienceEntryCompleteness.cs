using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExperienceEntryCompleteness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_experience_entries_OrganizationId_PersonId_IsArchived",
                schema: "growth",
                table: "experience_entries");

            migrationBuilder.AddColumn<bool>(
                name: "IsComplete",
                schema: "growth",
                table: "experience_entries",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_experience_entries_OrganizationId_PersonId_IsArchived_IsCom~",
                schema: "growth",
                table: "experience_entries",
                columns: new[] { "OrganizationId", "PersonId", "IsArchived", "IsComplete" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_experience_entries_OrganizationId_PersonId_IsArchived_IsCom~",
                schema: "growth",
                table: "experience_entries");

            migrationBuilder.DropColumn(
                name: "IsComplete",
                schema: "growth",
                table: "experience_entries");

            migrationBuilder.CreateIndex(
                name: "IX_experience_entries_OrganizationId_PersonId_IsArchived",
                schema: "growth",
                table: "experience_entries",
                columns: new[] { "OrganizationId", "PersonId", "IsArchived" });
        }
    }
}
