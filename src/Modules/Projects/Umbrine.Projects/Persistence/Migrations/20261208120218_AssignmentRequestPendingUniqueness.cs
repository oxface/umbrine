using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AssignmentRequestPendingUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_assignment_requests_OrganizationId_Status_RequestedAt",
                schema: "projects",
                table: "assignment_requests",
                columns: new[] { "OrganizationId", "Status", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "ux_assignment_requests_pending_person_date",
                schema: "projects",
                table: "assignment_requests",
                columns: new[] { "OrganizationId", "PersonId", "WorkDate" },
                unique: true,
                filter: "\"Status\" = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_assignment_requests_OrganizationId_Status_RequestedAt",
                schema: "projects",
                table: "assignment_requests");

            migrationBuilder.DropIndex(
                name: "ux_assignment_requests_pending_person_date",
                schema: "projects",
                table: "assignment_requests");
        }
    }
}
