using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonnelOffboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_onboarding_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "onboarding_cases");

            migrationBuilder.AddColumn<int>(
                name: "Purpose",
                schema: "personnel",
                table: "onboarding_presets",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Purpose",
                schema: "personnel",
                table: "onboarding_cases",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_cases_OrganizationId_EmploymentPeriodId_Purpose",
                schema: "personnel",
                table: "onboarding_cases",
                columns: new[] { "OrganizationId", "EmploymentPeriodId", "Purpose" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_onboarding_cases_OrganizationId_EmploymentPeriodId_Purpose",
                schema: "personnel",
                table: "onboarding_cases");

            migrationBuilder.DropColumn(
                name: "Purpose",
                schema: "personnel",
                table: "onboarding_presets");

            migrationBuilder.DropColumn(
                name: "Purpose",
                schema: "personnel",
                table: "onboarding_cases");

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "onboarding_cases",
                columns: new[] { "OrganizationId", "EmploymentPeriodId" },
                unique: true);
        }
    }
}
