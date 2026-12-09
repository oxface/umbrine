using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseCancelledProbationPeriod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_probation_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases");

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "EmploymentPeriodId" },
                unique: true,
                filter: "\"EmploymentPeriodId\" IS NOT NULL AND \"State\" <> 3");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_probation_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases");

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "EmploymentPeriodId" },
                unique: true,
                filter: "\"EmploymentPeriodId\" IS NOT NULL");
        }
    }
}
