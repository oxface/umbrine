using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectParticipationLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                schema: "projects",
                table: "projects",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "EndedOn",
                schema: "projects",
                table: "projects",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "projects",
                table: "projects",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClosedAt",
                schema: "projects",
                table: "customer_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "assignment_requests",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecisionNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assignment_requests", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_assignment_requests_assignments_OrganizationId_AssignmentId",
                        columns: x => new { x.OrganizationId, x.AssignmentId },
                        principalSchema: "projects",
                        principalTable: "assignments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assignment_requests_OrganizationId_AssignmentId",
                schema: "projects",
                table: "assignment_requests",
                columns: new[] { "OrganizationId", "AssignmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_assignment_requests_OrganizationId_PersonId_RequestedAt",
                schema: "projects",
                table: "assignment_requests",
                columns: new[] { "OrganizationId", "PersonId", "RequestedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assignment_requests",
                schema: "projects");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "EndedOn",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                schema: "projects",
                table: "customer_accounts");
        }
    }
}
