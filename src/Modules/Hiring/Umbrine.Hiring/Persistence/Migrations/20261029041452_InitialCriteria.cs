using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCriteria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "hiring");

            migrationBuilder.CreateTable(
                name: "criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DraftNumber = table.Column<int>(type: "integer", nullable: true),
                    PublishedNumber = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criteria", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "history",
                schema: "hiring",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actor_kind = table.Column<int>(type: "integer", nullable: false),
                    actor_key = table.Column<string>(type: "text", nullable: true),
                    initiator_kind = table.Column<int>(type: "integer", nullable: true),
                    initiator_key = table.Column<string>(type: "text", nullable: true),
                    source = table.Column<string>(type: "text", nullable: false),
                    action = table.Column<string>(type: "text", nullable: false),
                    subject_type = table.Column<string>(type: "text", nullable: false),
                    subject_key = table.Column<string>(type: "text", nullable: true),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    details = table.Column<JsonElement>(type: "jsonb", nullable: false),
                    reason_code = table.Column<string>(type: "text", nullable: true),
                    tenant_key = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_history", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "criterion_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    MessagesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true),
                    Scope = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criterion_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_criterion_conversations_criteria_OrganizationId_CriterionId",
                        columns: x => new { x.OrganizationId, x.CriterionId },
                        principalSchema: "hiring",
                        principalTable: "criteria",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "criterion_revisions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    ContentJson = table.Column<string>(type: "jsonb", nullable: false),
                    Context = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criterion_revisions", x => new { x.OrganizationId, x.CriterionId, x.Number });
                    table.ForeignKey(
                        name: "FK_criterion_revisions_criteria_OrganizationId_CriterionId",
                        columns: x => new { x.OrganizationId, x.CriterionId },
                        principalSchema: "hiring",
                        principalTable: "criteria",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "workflow_checkpoints",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: false),
                    SessionId = table.Column<string>(type: "text", nullable: false),
                    ParentId = table.Column<string>(type: "text", nullable: true),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    Payload = table.Column<string>(type: "json", nullable: false)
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
                name: "IX_criteria_OrganizationId_Slug",
                schema: "hiring",
                table: "criteria",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_criterion_conversations_OrganizationId_CriterionId_OwnerId_~",
                schema: "hiring",
                table: "criterion_conversations",
                columns: new[] { "OrganizationId", "CriterionId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_subject_timeline",
                schema: "hiring",
                table: "history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_workflow_checkpoints_OrganizationId_ConversationId_SessionI~",
                schema: "hiring",
                table: "workflow_checkpoints",
                columns: new[] { "OrganizationId", "ConversationId", "SessionId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "criterion_revisions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "history",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_checkpoints",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "criterion_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "criteria",
                schema: "hiring");
        }
    }
}
