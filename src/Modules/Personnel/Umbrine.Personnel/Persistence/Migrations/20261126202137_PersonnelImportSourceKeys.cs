using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations;

/// <inheritdoc />
public partial class PersonnelImportSourceKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImportSourceKey",
            schema: "personnel",
            table: "people",
            type: "character varying(80)",
            maxLength: 80,
            nullable: true,
            collation: "C");

        migrationBuilder.CreateIndex(
            name: "ux_people_import_source_key",
            schema: "personnel",
            table: "people",
            columns: ["OrganizationId", "ImportSourceKey"],
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ux_people_import_source_key",
            schema: "personnel",
            table: "people");

        migrationBuilder.DropColumn(
            name: "ImportSourceKey",
            schema: "personnel",
            table: "people");
    }
}
