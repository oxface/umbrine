using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConfirmedHireEmployment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "employment_periods",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employment_periods", x => new { x.OrganizationId, x.Id });
                    table.UniqueConstraint("AK_employment_periods_OrganizationId_PersonId_Id", x => new { x.OrganizationId, x.PersonId, x.Id });
                    table.ForeignKey(
                        name: "FK_employment_periods_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "EmploymentPeriodId" },
                unique: true,
                filter: "\"EmploymentPeriodId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_PersonId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "PersonId", "EmploymentPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_employment_periods_OrganizationId_PersonId",
                schema: "personnel",
                table: "employment_periods",
                columns: new[] { "OrganizationId", "PersonId" },
                unique: true,
                filter: "\"EndOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employment_periods_OrganizationId_SourceId",
                schema: "personnel",
                table: "employment_periods",
                columns: new[] { "OrganizationId", "SourceId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_probation_cases_employment_periods_OrganizationId_PersonId_~",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "PersonId", "EmploymentPeriodId" },
                principalSchema: "personnel",
                principalTable: "employment_periods",
                principalColumns: new[] { "OrganizationId", "PersonId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_probation_cases_employment_periods_OrganizationId_PersonId_~",
                schema: "personnel",
                table: "probation_cases");

            migrationBuilder.DropTable(
                name: "employment_periods",
                schema: "personnel");

            migrationBuilder.DropIndex(
                name: "IX_probation_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases");

            migrationBuilder.DropIndex(
                name: "IX_probation_cases_OrganizationId_PersonId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases");

            migrationBuilder.DropColumn(
                name: "EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases");
        }
    }
}
