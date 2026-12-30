using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Handbook.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230161510_AdoptGloaming040 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_history",
            schema: "handbook",
            table: "history");

        migrationBuilder.RenameIndex(
            name: "ix_audit_subject_timeline",
            schema: "handbook",
            table: "history",
            newName: "ix_history_subject_timeline");

        migrationBuilder.AddPrimaryKey(
            name: "pk_history",
            schema: "handbook",
            table: "history",
            column: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_history",
            schema: "handbook",
            table: "history");

        migrationBuilder.RenameIndex(
            name: "ix_history_subject_timeline",
            schema: "handbook",
            table: "history",
            newName: "ix_audit_subject_timeline");

        migrationBuilder.AddPrimaryKey(
            name: "PK_history",
            schema: "handbook",
            table: "history",
            column: "id");
    }
}
