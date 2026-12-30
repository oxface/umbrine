using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations.Operations;

/// <inheritdoc />
public partial class _20261230161507_AdoptGloaming040 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_operations_history",
            schema: "access",
            table: "operations_history");

        migrationBuilder.AddPrimaryKey(
            name: "pk_operations_history",
            schema: "access",
            table: "operations_history",
            column: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_operations_history",
            schema: "access",
            table: "operations_history");

        migrationBuilder.AddPrimaryKey(
            name: "PK_operations_history",
            schema: "access",
            table: "operations_history",
            column: "id");
    }
}
