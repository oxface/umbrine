using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonReportingLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "reporting_timelines",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reporting_timelines", x => new { x.OrganizationId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_reporting_timelines_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reporting_lines",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManagerId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PreviousPeriodId = table.Column<Guid>(type: "uuid", nullable: true),
                    PreviousEndsOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reporting_lines", x => new { x.OrganizationId, x.PersonId, x.Id });
                    table.ForeignKey(
                        name: "FK_reporting_lines_people_OrganizationId_ManagerId",
                        columns: x => new { x.OrganizationId, x.ManagerId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reporting_lines_reporting_timelines_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "reporting_timelines",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_reporting_lines_OrganizationId_ManagerId",
                schema: "personnel",
                table: "reporting_lines",
                columns: new[] { "OrganizationId", "ManagerId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reporting_lines",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "reporting_timelines",
                schema: "personnel");
        }
    }
}
