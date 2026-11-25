using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonnelChecklistDateChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AccessCutoffToReview",
                schema: "personnel",
                table: "onboarding_cases",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PresetWorkingDayOffset",
                schema: "personnel",
                table: "onboarding_activities",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ProposedDueOn",
                schema: "personnel",
                table: "onboarding_activities",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ConfirmedStartOn",
                schema: "personnel",
                table: "employment_periods",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccessCutoffToReview",
                schema: "personnel",
                table: "onboarding_cases");

            migrationBuilder.DropColumn(
                name: "PresetWorkingDayOffset",
                schema: "personnel",
                table: "onboarding_activities");

            migrationBuilder.DropColumn(
                name: "ProposedDueOn",
                schema: "personnel",
                table: "onboarding_activities");

            migrationBuilder.DropColumn(
                name: "ConfirmedStartOn",
                schema: "personnel",
                table: "employment_periods");
        }
    }
}
