using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Handbook.Persistence.Migrations;

/// <inheritdoc />
public partial class HandbookDraftAssistant : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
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
                    principalColumns: ["OrganizationId", "Id"],
                    onDelete: ReferentialAction.Restrict);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "draft_conversations",
            schema: "handbook");
    }
}
