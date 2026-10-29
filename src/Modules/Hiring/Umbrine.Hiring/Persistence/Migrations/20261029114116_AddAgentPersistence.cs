using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAgentPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "workflow_checkpoints",
                schema: "hiring");

            migrationBuilder.DropColumn(
                name: "MessagesJson",
                schema: "hiring",
                table: "criterion_conversations");

            migrationBuilder.CreateTable(
                name: "agent_checkpoints",
                schema: "hiring",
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
                schema: "hiring",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConversationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Id = table.Column<string>(type: "text", nullable: false),
                    AgentKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SessionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ParentId = table.Column<string>(type: "text", nullable: true),
                    Messages = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agent_history", x => new { x.PartitionKey, x.ConversationKey, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "conversation_entries",
                schema: "hiring",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConversationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    Payload = table.Column<string>(type: "text", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversation_entries", x => new { x.PartitionKey, x.ConversationKey, x.Id });
                });

            migrationBuilder.CreateIndex(
                name: "IX_agent_checkpoints_PartitionKey_ConversationKey_SessionId_Se~",
                schema: "hiring",
                table: "agent_checkpoints",
                columns: new[] { "PartitionKey", "ConversationKey", "SessionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_conversation_entries_PartitionKey_ConversationKey_Sequence",
                schema: "hiring",
                table: "conversation_entries",
                columns: new[] { "PartitionKey", "ConversationKey", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_checkpoints",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "agent_history",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "conversation_entries",
                schema: "hiring");

            migrationBuilder.AddColumn<string>(
                name: "MessagesJson",
                schema: "hiring",
                table: "criterion_conversations",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "workflow_checkpoints",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: false),
                    ParentId = table.Column<string>(type: "text", nullable: true),
                    Payload = table.Column<string>(type: "json", nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    SessionId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_checkpoints", x => new { x.OrganizationId, x.ConversationId, x.CheckpointId });
                    table.ForeignKey(
                        name: "FK_workflow_checkpoints_criterion_conversations_OrganizationId~",
                        columns: x => new { x.OrganizationId, x.ConversationId },
                        principalSchema: "hiring",
                        principalTable: "criterion_conversations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_workflow_checkpoints_OrganizationId_ConversationId_SessionI~",
                schema: "hiring",
                table: "workflow_checkpoints",
                columns: new[] { "OrganizationId", "ConversationId", "SessionId", "Sequence" },
                unique: true);
        }
    }
}
