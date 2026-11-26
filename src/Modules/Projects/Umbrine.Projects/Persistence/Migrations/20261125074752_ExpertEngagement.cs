using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpertEngagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "expert_requests",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterName = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    IsCancelled = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expert_requests", x => new { x.OrganizationId, x.Id });
                    table.CheckConstraint("ck_expert_request_dates", "\"EndsOn\" IS NOT NULL AND \"EndsOn\" >= \"StartsOn\"");
                });

            migrationBuilder.CreateTable(
                name: "expert_invitations",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expert_invitations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_expert_invitations_assignments_OrganizationId_AssignmentId",
                        columns: x => new { x.OrganizationId, x.AssignmentId },
                        principalSchema: "projects",
                        principalTable: "assignments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_expert_invitations_expert_requests_OrganizationId_RequestId",
                        columns: x => new { x.OrganizationId, x.RequestId },
                        principalSchema: "projects",
                        principalTable: "expert_requests",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_expert_invitations_OrganizationId_AssignmentId",
                schema: "projects",
                table: "expert_invitations",
                columns: new[] { "OrganizationId", "AssignmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_expert_invitations_OrganizationId_RequestId_PersonId",
                schema: "projects",
                table: "expert_invitations",
                columns: new[] { "OrganizationId", "RequestId", "PersonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_expert_invitations_OrganizationId_UserId_Status",
                schema: "projects",
                table: "expert_invitations",
                columns: new[] { "OrganizationId", "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_expert_requests_OrganizationId_RequesterUserId_Id",
                schema: "projects",
                table: "expert_requests",
                columns: new[] { "OrganizationId", "RequesterUserId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "expert_invitations",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "expert_requests",
                schema: "projects");
        }
    }
}
