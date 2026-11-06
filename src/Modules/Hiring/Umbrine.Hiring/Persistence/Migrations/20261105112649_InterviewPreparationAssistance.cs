using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InterviewPreparationAssistance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeliveryNotes",
                schema: "hiring",
                table: "interview_preparation_sections",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsBackup",
                schema: "hiring",
                table: "interview_preparation_materials",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Rationale",
                schema: "hiring",
                table: "interview_preparation_materials",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "interview_preparation_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    ParticipantIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    InputSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_preparation_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_preparation_conversations_considerations_Organiza~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_interview_preparation_conversations_OrganizationId_Consider~",
                schema: "hiring",
                table: "interview_preparation_conversations",
                columns: new[] { "OrganizationId", "ConsiderationId", "OwnerId", "UpdatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "interview_preparation_conversations",
                schema: "hiring");

            migrationBuilder.DropColumn(
                name: "DeliveryNotes",
                schema: "hiring",
                table: "interview_preparation_sections");

            migrationBuilder.DropColumn(
                name: "IsBackup",
                schema: "hiring",
                table: "interview_preparation_materials");

            migrationBuilder.DropColumn(
                name: "Rationale",
                schema: "hiring",
                table: "interview_preparation_materials");
        }
    }
}
