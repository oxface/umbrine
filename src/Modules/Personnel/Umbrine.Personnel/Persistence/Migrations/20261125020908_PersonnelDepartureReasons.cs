using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonnelDepartureReasons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DepartureReason",
                schema: "personnel",
                table: "onboarding_presets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepartureReason",
                schema: "personnel",
                table: "employment_periods",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DepartureReason",
                schema: "personnel",
                table: "onboarding_presets");

            migrationBuilder.DropColumn(
                name: "DepartureReason",
                schema: "personnel",
                table: "employment_periods");
        }
    }
}
