using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReportingMonthClosure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "month_closures",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    MonthStart = table.Column<DateOnly>(type: "date", nullable: false),
                    ClosedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpectedHours = table.Column<decimal>(type: "numeric", nullable: false),
                    ApprovedWorkHours = table.Column<decimal>(type: "numeric", nullable: false),
                    AcceptedAbsenceHours = table.Column<decimal>(type: "numeric", nullable: false),
                    ProvisionalLeaveHours = table.Column<decimal>(type: "numeric", nullable: false),
                    Absences = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_month_closures", x => new { x.OrganizationId, x.PersonId, x.MonthStart });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "month_closures",
                schema: "time_reporting");
        }
    }
}
