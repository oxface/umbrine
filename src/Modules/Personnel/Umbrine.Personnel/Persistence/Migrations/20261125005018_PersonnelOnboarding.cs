using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonnelOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "onboarding_cases",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmploymentPeriodId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoiningOn = table.Column<DateOnly>(type: "date", nullable: false),
                    PresetName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_onboarding_cases", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_onboarding_cases_employment_periods_OrganizationId_PersonId~",
                        columns: x => new { x.OrganizationId, x.PersonId, x.EmploymentPeriodId },
                        principalSchema: "personnel",
                        principalTable: "employment_periods",
                        principalColumns: new[] { "OrganizationId", "PersonId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "onboarding_presets",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Activities = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_onboarding_presets", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "onboarding_activities",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    AssigneeId = table.Column<Guid>(type: "uuid", nullable: true),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_onboarding_activities", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_onboarding_activities_onboarding_cases_OrganizationId_CaseId",
                        columns: x => new { x.OrganizationId, x.CaseId },
                        principalSchema: "personnel",
                        principalTable: "onboarding_cases",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_activities_OrganizationId_AssigneeId_DueOn",
                schema: "personnel",
                table: "onboarding_activities",
                columns: new[] { "OrganizationId", "AssigneeId", "DueOn" },
                filter: "\"CompletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_activities_OrganizationId_CaseId",
                schema: "personnel",
                table: "onboarding_activities",
                columns: new[] { "OrganizationId", "CaseId" });

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "onboarding_cases",
                columns: new[] { "OrganizationId", "EmploymentPeriodId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_cases_OrganizationId_PersonId_EmploymentPeriodId",
                schema: "personnel",
                table: "onboarding_cases",
                columns: new[] { "OrganizationId", "PersonId", "EmploymentPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_cases_OrganizationId_PersonId_State",
                schema: "personnel",
                table: "onboarding_cases",
                columns: new[] { "OrganizationId", "PersonId", "State" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "onboarding_activities",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "onboarding_presets",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "onboarding_cases",
                schema: "personnel");
        }
    }
}
