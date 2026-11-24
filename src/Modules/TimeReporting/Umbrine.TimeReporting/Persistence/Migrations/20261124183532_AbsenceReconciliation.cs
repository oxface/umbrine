using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AbsenceReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AbsenceBasis",
                schema: "time_reporting",
                table: "month_closures",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "absence_reconciliations",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    AbsenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceVersion = table.Column<long>(type: "bigint", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    OriginalMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    ReportingMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Before = table.Column<string>(type: "jsonb", nullable: false),
                    After = table.Column<string>(type: "jsonb", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_absence_reconciliations", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateIndex(
                name: "IX_absence_reconciliations_OrganizationId_PersonId_AbsenceId_O~",
                schema: "time_reporting",
                table: "absence_reconciliations",
                columns: new[] { "OrganizationId", "PersonId", "AbsenceId", "OriginalMonth", "SourceVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_absence_reconciliations_OrganizationId_ReportingMonth_Status",
                schema: "time_reporting",
                table: "absence_reconciliations",
                columns: new[] { "OrganizationId", "ReportingMonth", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "absence_reconciliations",
                schema: "time_reporting");

            migrationBuilder.DropColumn(
                name: "AbsenceBasis",
                schema: "time_reporting",
                table: "month_closures");
        }
    }
}
