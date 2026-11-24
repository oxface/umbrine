using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReportingDeadlines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MonthEndDeadlineOffset",
                schema: "time_reporting",
                table: "settings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "MonthEndDeadlineTime",
                schema: "time_reporting",
                table: "settings",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WeeklyDeadlineDay",
                schema: "time_reporting",
                table: "settings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "WeeklyDeadlineTime",
                schema: "time_reporting",
                table: "settings",
                type: "time without time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MonthEndDeadlineOffset",
                schema: "time_reporting",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "MonthEndDeadlineTime",
                schema: "time_reporting",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "WeeklyDeadlineDay",
                schema: "time_reporting",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "WeeklyDeadlineTime",
                schema: "time_reporting",
                table: "settings");
        }
    }
}
