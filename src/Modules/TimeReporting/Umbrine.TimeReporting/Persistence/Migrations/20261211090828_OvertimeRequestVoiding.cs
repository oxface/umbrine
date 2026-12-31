using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OvertimeRequestVoiding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "VoidedAt",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VoidedByUserId",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_overtime_requests_voided_work",
                schema: "time_reporting",
                table: "overtime_requests",
                sql: "(\"VoidedAt\" IS NULL AND \"VoidedByUserId\" IS NULL)\nOR (\"VoidedAt\" IS NOT NULL AND \"VoidedByUserId\" IS NOT NULL\n    AND \"EntryId\" IS NOT NULL AND \"AdjustmentMonth\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_overtime_requests_voided_work",
                schema: "time_reporting",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "VoidedAt",
                schema: "time_reporting",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "VoidedByUserId",
                schema: "time_reporting",
                table: "overtime_requests");
        }
    }
}
