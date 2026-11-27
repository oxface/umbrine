using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlannedLeaveNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CoverageAssignment",
                schema: "personnel",
                table: "absences",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "NotificationOutcomeVersion",
                schema: "personnel",
                table: "absences",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "leave_notification_receipts",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientId = table.Column<Guid>(type: "uuid", nullable: false),
                    AbsenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Occurrence = table.Column<long>(type: "bigint", nullable: false),
                    ReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EmailedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EmailLeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    EmailLeaseUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave_notification_receipts", x => new { x.OrganizationId, x.RecipientId, x.AbsenceId, x.Kind, x.Occurrence });
                    table.ForeignKey(
                        name: "FK_leave_notification_receipts_absences_OrganizationId_Absence~",
                        columns: x => new { x.OrganizationId, x.AbsenceId },
                        principalSchema: "personnel",
                        principalTable: "absences",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_leave_notification_receipts_OrganizationId_AbsenceId",
                schema: "personnel",
                table: "leave_notification_receipts",
                columns: new[] { "OrganizationId", "AbsenceId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "leave_notification_receipts",
                schema: "personnel");

            migrationBuilder.DropColumn(
                name: "CoverageAssignment",
                schema: "personnel",
                table: "absences");

            migrationBuilder.DropColumn(
                name: "NotificationOutcomeVersion",
                schema: "personnel",
                table: "absences");
        }
    }
}
