using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReportingWorkReallocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ReallocationId",
                schema: "time_reporting",
                table: "entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_entries_OrganizationId_ReallocationId",
                schema: "time_reporting",
                table: "entries",
                columns: new[] { "OrganizationId", "ReallocationId" },
                filter: "\"ReallocationId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_entries_reallocation_reference",
                schema: "time_reporting",
                table: "entries",
                sql: "\"ReallocationId\" IS NULL OR \"OriginalEntryId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_entries_OrganizationId_ReallocationId",
                schema: "time_reporting",
                table: "entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_entries_reallocation_reference",
                schema: "time_reporting",
                table: "entries");

            migrationBuilder.DropColumn(
                name: "ReallocationId",
                schema: "time_reporting",
                table: "entries");
        }
    }
}
