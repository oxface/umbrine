using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReportingHoursAdjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_entries_positive_hours",
                schema: "time_reporting",
                table: "entries");

            migrationBuilder.AddColumn<DateOnly>(
                name: "AdjustmentMonth",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CorrectionReason",
                schema: "time_reporting",
                table: "entry_history",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OriginalEntryId",
                schema: "time_reporting",
                table: "entry_history",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CorrectionReason",
                schema: "time_reporting",
                table: "entries",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OriginalEntryId",
                schema: "time_reporting",
                table: "entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_entries_hours",
                schema: "time_reporting",
                table: "entries",
                sql: "(\"OriginalEntryId\" IS NULL AND \"CorrectionReason\" IS NULL AND \"Hours\" > 0)\nOR (\"OriginalEntryId\" IS NOT NULL AND \"CorrectionReason\" IS NOT NULL\n    AND \"Hours\" <> 0 AND \"WorkDate\" < \"MonthStart\" AND NOT \"IsProvisional\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_entries_hours",
                schema: "time_reporting",
                table: "entries");

            migrationBuilder.DropColumn(
                name: "AdjustmentMonth",
                schema: "time_reporting",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "CorrectionReason",
                schema: "time_reporting",
                table: "entry_history");

            migrationBuilder.DropColumn(
                name: "OriginalEntryId",
                schema: "time_reporting",
                table: "entry_history");

            migrationBuilder.DropColumn(
                name: "CorrectionReason",
                schema: "time_reporting",
                table: "entries");

            migrationBuilder.DropColumn(
                name: "OriginalEntryId",
                schema: "time_reporting",
                table: "entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_entries_positive_hours",
                schema: "time_reporting",
                table: "entries",
                sql: "\"Hours\" > 0");
        }
    }
}
