using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationWorkingCalendar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly[]>(
                name: "Holidays",
                schema: "access",
                table: "organizations",
                type: "date[]",
                nullable: false,
                defaultValueSql: "ARRAY[]::date[]");

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                schema: "access",
                table: "organizations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "UTC");

            migrationBuilder.AddColumn<int[]>(
                name: "WorkingDayNumbers",
                schema: "access",
                table: "organizations",
                type: "integer[]",
                nullable: false,
                defaultValueSql: "ARRAY[1, 2, 3, 4, 5]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Holidays",
                schema: "access",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                schema: "access",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "WorkingDayNumbers",
                schema: "access",
                table: "organizations");
        }
    }
}
