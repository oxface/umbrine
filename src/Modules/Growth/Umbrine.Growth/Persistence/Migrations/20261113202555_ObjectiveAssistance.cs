using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ObjectiveAssistance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "agent_checkpoints",
                schema: "growth",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConversationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: false),
                    SessionId = table.Column<string>(type: "text", nullable: false),
                    ParentId = table.Column<string>(type: "text", nullable: true),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    Payload = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agent_checkpoints", x => new { x.PartitionKey, x.ConversationKey, x.CheckpointId });
                });

            migrationBuilder.CreateTable(
                name: "agent_history",
                schema: "growth",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConversationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Id = table.Column<string>(type: "text", nullable: false),
                    AgentKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SessionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ParentId = table.Column<string>(type: "text", nullable: true),
                    Messages = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agent_history", x => new { x.PartitionKey, x.ConversationKey, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "conversation_entries",
                schema: "growth",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConversationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    Payload = table.Column<string>(type: "text", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversation_entries", x => new { x.PartitionKey, x.ConversationKey, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "objective_assistance_conversations",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Proposal = table.Column<string>(type: "jsonb", nullable: true),
                    Requirements = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_assistance_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_objective_assistance_conversations_roadmap_objectives_Organ~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "objective_assistance_results",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AppliedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_assistance_results", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_objective_assistance_results_roadmap_objectives_Organizatio~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_agent_checkpoints_PartitionKey_ConversationKey_SessionId_Se~",
                schema: "growth",
                table: "agent_checkpoints",
                columns: new[] { "PartitionKey", "ConversationKey", "SessionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_conversation_entries_PartitionKey_ConversationKey_Sequence",
                schema: "growth",
                table: "conversation_entries",
                columns: new[] { "PartitionKey", "ConversationKey", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_objective_assistance_conversations_OrganizationId_Objective~",
                schema: "growth",
                table: "objective_assistance_conversations",
                columns: new[] { "OrganizationId", "ObjectiveId", "OwnerId", "OwnerPersonId", "Kind", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_objective_assistance_results_OrganizationId_ObjectiveId_App~",
                schema: "growth",
                table: "objective_assistance_results",
                columns: new[] { "OrganizationId", "ObjectiveId", "AppliedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_checkpoints",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "agent_history",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "conversation_entries",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_assistance_conversations",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_assistance_results",
                schema: "growth");
        }
    }
}
