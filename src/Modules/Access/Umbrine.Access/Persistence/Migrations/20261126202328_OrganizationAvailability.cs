using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationAvailability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "access");

            migrationBuilder.CreateTable(
                name: "organization_availability",
                schema: "access",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_availability", x => x.OrganizationId);
                    table.ForeignKey(
                        name: "FK_organization_availability_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "organization_availability_history",
                schema: "access",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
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
                    tenant_key = table.Column<string>(type: "text", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_availability_history", x => x.id);
                }
            );

            migrationBuilder.CreateIndex(
                name: "ix_organization_availability_history_timeline",
                schema: "access",
                table: "organization_availability_history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "organization_availability", schema: "access");

            migrationBuilder.DropTable(name: "organization_availability_history", schema: "access");
        }
    }
}
