using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonnelWorkflowNotificationReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_leave_notification_receipts_absences_OrganizationId_Absence~",
                schema: "personnel",
                table: "leave_notification_receipts"
            );
            migrationBuilder.DropIndex(
                name: "IX_leave_notification_receipts_OrganizationId_AbsenceId",
                schema: "personnel",
                table: "leave_notification_receipts"
            );
            migrationBuilder.RenameTable(
                name: "leave_notification_receipts",
                schema: "personnel",
                newName: "workflow_notification_receipts"
            );
            migrationBuilder.RenameColumn(
                name: "AbsenceId",
                schema: "personnel",
                table: "workflow_notification_receipts",
                newName: "SubjectId"
            );
            migrationBuilder.Sql(
                """
                ALTER TABLE personnel.workflow_notification_receipts
                RENAME CONSTRAINT "PK_leave_notification_receipts" TO "PK_workflow_notification_receipts";
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM personnel.workflow_notification_receipts WHERE "Kind" LIKE 'probation.%';
                ALTER TABLE personnel.workflow_notification_receipts
                RENAME CONSTRAINT "PK_workflow_notification_receipts" TO "PK_leave_notification_receipts";
                """
            );
            migrationBuilder.RenameColumn(
                name: "SubjectId",
                schema: "personnel",
                table: "workflow_notification_receipts",
                newName: "AbsenceId"
            );
            migrationBuilder.RenameTable(
                name: "workflow_notification_receipts",
                schema: "personnel",
                newName: "leave_notification_receipts"
            );
            migrationBuilder.CreateIndex(
                name: "IX_leave_notification_receipts_OrganizationId_AbsenceId",
                schema: "personnel",
                table: "leave_notification_receipts",
                columns: new[] { "OrganizationId", "AbsenceId" }
            );
            migrationBuilder.AddForeignKey(
                name: "FK_leave_notification_receipts_absences_OrganizationId_Absence~",
                schema: "personnel",
                table: "leave_notification_receipts",
                columns: new[] { "OrganizationId", "AbsenceId" },
                principalSchema: "personnel",
                principalTable: "absences",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Cascade
            );
        }
    }
}
