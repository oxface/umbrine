using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpertOpportunities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "InterestDeadline",
                schema: "projects",
                table: "expert_requests",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid[]>(
                name: "OpportunityAudiencePersonIds",
                schema: "projects",
                table: "expert_requests",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.AddColumn<bool>(
                name: "OpportunityClosed",
                schema: "projects",
                table: "expert_requests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "expert_interests",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expert_interests", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_expert_interests_expert_requests_OrganizationId_RequestId",
                        columns: x => new { x.OrganizationId, x.RequestId },
                        principalSchema: "projects",
                        principalTable: "expert_requests",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_expert_interest_request_person",
                schema: "projects",
                table: "expert_interests",
                columns: new[] { "OrganizationId", "RequestId", "PersonId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "expert_interests",
                schema: "projects");

            migrationBuilder.DropColumn(
                name: "InterestDeadline",
                schema: "projects",
                table: "expert_requests");

            migrationBuilder.DropColumn(
                name: "OpportunityAudiencePersonIds",
                schema: "projects",
                table: "expert_requests");

            migrationBuilder.DropColumn(
                name: "OpportunityClosed",
                schema: "projects",
                table: "expert_requests");
        }
    }
}
