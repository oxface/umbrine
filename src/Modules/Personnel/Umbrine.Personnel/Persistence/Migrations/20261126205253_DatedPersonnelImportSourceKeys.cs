using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations;

/// <inheritdoc />
public partial class DatedPersonnelImportSourceKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImportSourceKey",
            schema: "personnel",
            table: "reporting_lines",
            type: "character varying(80)",
            maxLength: 80,
            nullable: true,
            collation: "C");

        migrationBuilder.AddColumn<string>(
            name: "ImportSourceKey",
            schema: "personnel",
            table: "affiliations",
            type: "character varying(80)",
            maxLength: 80,
            nullable: true,
            collation: "C");

        migrationBuilder.CreateIndex(
            name: "ux_reporting_lines_import_source_key",
            schema: "personnel",
            table: "reporting_lines",
            columns: ["OrganizationId", "ImportSourceKey"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_affiliations_import_source_key",
            schema: "personnel",
            table: "affiliations",
            columns: ["OrganizationId", "ImportSourceKey"],
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ux_reporting_lines_import_source_key",
            schema: "personnel",
            table: "reporting_lines");

        migrationBuilder.DropIndex(
            name: "ux_affiliations_import_source_key",
            schema: "personnel",
            table: "affiliations");

        migrationBuilder.DropColumn(
            name: "ImportSourceKey",
            schema: "personnel",
            table: "reporting_lines");

        migrationBuilder.DropColumn(
            name: "ImportSourceKey",
            schema: "personnel",
            table: "affiliations");
    }
}
