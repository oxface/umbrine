using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations;

/// <inheritdoc />
public partial class ProjectImportSourceKeys : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ImportSourceKey",
            schema: "projects",
            table: "projects",
            type: "character varying(80)",
            maxLength: 80,
            nullable: true,
            collation: "C");

        migrationBuilder.AddColumn<string>(
            name: "ImportSourceKey",
            schema: "projects",
            table: "customer_accounts",
            type: "character varying(80)",
            maxLength: 80,
            nullable: true,
            collation: "C");

        migrationBuilder.AddColumn<string>(
            name: "ImportSourceKey",
            schema: "projects",
            table: "assignments",
            type: "character varying(80)",
            maxLength: 80,
            nullable: true,
            collation: "C");

        migrationBuilder.CreateIndex(
            name: "ux_projects_import_source_key",
            schema: "projects",
            table: "projects",
            columns: ["OrganizationId", "ImportSourceKey"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_customer_accounts_import_source_key",
            schema: "projects",
            table: "customer_accounts",
            columns: ["OrganizationId", "ImportSourceKey"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_assignments_import_source_key",
            schema: "projects",
            table: "assignments",
            columns: ["OrganizationId", "ImportSourceKey"],
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ux_projects_import_source_key",
            schema: "projects",
            table: "projects");

        migrationBuilder.DropIndex(
            name: "ux_customer_accounts_import_source_key",
            schema: "projects",
            table: "customer_accounts");

        migrationBuilder.DropIndex(
            name: "ux_assignments_import_source_key",
            schema: "projects",
            table: "assignments");

        migrationBuilder.DropColumn(
            name: "ImportSourceKey",
            schema: "projects",
            table: "projects");

        migrationBuilder.DropColumn(
            name: "ImportSourceKey",
            schema: "projects",
            table: "customer_accounts");

        migrationBuilder.DropColumn(
            name: "ImportSourceKey",
            schema: "projects",
            table: "assignments");
    }
}
