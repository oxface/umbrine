using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OpeningCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Code",
                schema: "hiring",
                table: "openings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CodeSlug",
                schema: "hiring",
                table: "openings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                collation: "C");

            migrationBuilder.CreateTable(
                name: "opening_addresses",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_addresses", x => new { x.OrganizationId, x.Slug });
                    table.ForeignKey(
                        name: "FK_opening_addresses_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_opening_addresses_OrganizationId_OpeningId",
                schema: "hiring",
                table: "opening_addresses",
                columns: new[] { "OrganizationId", "OpeningId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "opening_addresses",
                schema: "hiring");

            migrationBuilder.DropColumn(
                name: "Code",
                schema: "hiring",
                table: "openings");

            migrationBuilder.DropColumn(
                name: "CodeSlug",
                schema: "hiring",
                table: "openings");
        }
    }
}
