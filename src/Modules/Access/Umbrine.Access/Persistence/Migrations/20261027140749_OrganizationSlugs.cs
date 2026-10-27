using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationSlugs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Slug",
                schema: "access",
                table: "organizations",
                type: "character varying(63)",
                maxLength: 63,
                nullable: false,
                collation: "C");

            migrationBuilder.CreateTable(
                name: "organization_addresses",
                schema: "access",
                columns: table => new
                {
                    Slug = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false, collation: "C"),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization_addresses", x => x.Slug);
                    table.CheckConstraint("ck_organization_addresses_slug", "\"Slug\" ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");
                    table.ForeignKey(
                        name: "FK_organization_addresses_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_organizations_slug",
                schema: "access",
                table: "organizations",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_addresses_OrganizationId",
                schema: "access",
                table: "organization_addresses",
                column: "OrganizationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_addresses",
                schema: "access");

            migrationBuilder.DropIndex(
                name: "ux_organizations_slug",
                schema: "access",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "Slug",
                schema: "access",
                table: "organizations");
        }
    }
}
