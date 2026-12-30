using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations.Availability;

/// <inheritdoc />
public partial class _20261230161505_AdoptGloaming040 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_organization_availability_history",
            schema: "access",
            table: "organization_availability_history");

        migrationBuilder.AddPrimaryKey(
            name: "pk_organization_availability_history",
            schema: "access",
            table: "organization_availability_history",
            column: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_organization_availability_history",
            schema: "access",
            table: "organization_availability_history");

        migrationBuilder.AddPrimaryKey(
            name: "PK_organization_availability_history",
            schema: "access",
            table: "organization_availability_history",
            column: "id");
    }
}
