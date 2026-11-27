using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class V1OrganizationControlsAndImportKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ExpertPublishingEnabled",
                schema: "access",
                table: "organizations",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDemo",
                schema: "access",
                table: "organizations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ImportSourceKey",
                schema: "access",
                table: "organization_structure_definitions",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true,
                collation: "C");

            migrationBuilder.CreateIndex(
                name: "ux_structure_definitions_import_source_key",
                schema: "access",
                table: "organization_structure_definitions",
                columns: new[] { "OrganizationId", "ImportSourceKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_structure_definitions_import_source_key",
                schema: "access",
                table: "organization_structure_definitions");

            migrationBuilder.DropColumn(
                name: "ExpertPublishingEnabled",
                schema: "access",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "IsDemo",
                schema: "access",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "ImportSourceKey",
                schema: "access",
                table: "organization_structure_definitions");
        }
    }
}
