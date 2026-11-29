using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations.Operations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "access");

            migrationBuilder.CreateTable(
                name: "expert_publishing_policy",
                schema: "access",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Entitled = table.Column<bool>(type: "boolean", nullable: false),
                    RolloutEligible = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expert_publishing_policy", x => x.OrganizationId);
                    table.ForeignKey(
                        name: "FK_expert_publishing_policy_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "operations_history",
                schema: "access",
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
                    table.PrimaryKey("PK_operations_history", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "support_sessions",
                schema: "access",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    StaffIssuer = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StaffSubject = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    OperatorName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    EffectiveUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    PageSlug = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: true),
                    PublishedVersion = table.Column<long>(type: "bigint", nullable: true),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_support_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_support_sessions_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_operations_history_subject_timeline",
                schema: "access",
                table: "operations_history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_operations_history_tenant_key_action_occurred_at",
                schema: "access",
                table: "operations_history",
                columns: new[] { "tenant_key", "action", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "IX_support_sessions_OrganizationId_RequestedAt",
                schema: "access",
                table: "support_sessions",
                columns: new[] { "OrganizationId", "RequestedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "expert_publishing_policy",
                schema: "access");

            migrationBuilder.DropTable(
                name: "operations_history",
                schema: "access");

            migrationBuilder.DropTable(
                name: "support_sessions",
                schema: "access");
        }
    }
}
