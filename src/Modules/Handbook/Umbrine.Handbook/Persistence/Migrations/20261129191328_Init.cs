using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Handbook.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "handbook");

            migrationBuilder.CreateTable(
                name: "history",
                schema: "handbook",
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
                name: "pages",
                schema: "handbook",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PublishedVersion = table.Column<long>(type: "bigint", nullable: true),
                    DraftMarkdown = table.Column<string>(type: "text", nullable: false),
                    DraftPosition = table.Column<int>(type: "integer", nullable: false),
                    DraftSection = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DraftTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PublishedMarkdown = table.Column<string>(type: "text", nullable: true),
                    PublishedPosition = table.Column<int>(type: "integer", nullable: true),
                    PublishedSection = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PublishedTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pages", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "draft_conversations",
                schema: "handbook",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PageId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "json", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_handbook_draft_conversations", x => new { x.OrganizationId, x.PageId, x.OwnerId });
                    table.ForeignKey(
                        name: "FK_draft_conversations_pages_OrganizationId_PageId",
                        columns: x => new { x.OrganizationId, x.PageId },
                        principalSchema: "handbook",
                        principalTable: "pages",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_subject_timeline",
                schema: "handbook",
                table: "history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ux_handbook_pages_organization_slug",
                schema: "handbook",
                table: "pages",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "draft_conversations",
                schema: "handbook");

            migrationBuilder.DropTable(
                name: "history",
                schema: "handbook");

            migrationBuilder.DropTable(
                name: "pages",
                schema: "handbook");
        }
    }
}
