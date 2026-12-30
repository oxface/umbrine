using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Inference.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230161518_AdoptGloaming040 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_history",
            schema: "inference",
            table: "history");

        migrationBuilder.RenameIndex(
            name: "ix_audit_subject_timeline",
            schema: "inference",
            table: "history",
            newName: "ix_history_subject_timeline");

        migrationBuilder.AddPrimaryKey(
            name: "pk_history",
            schema: "inference",
            table: "history",
            column: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_history",
            schema: "inference",
            table: "history");

        migrationBuilder.RenameIndex(
            name: "ix_history_subject_timeline",
            schema: "inference",
            table: "history",
            newName: "ix_audit_subject_timeline");

        migrationBuilder.AddPrimaryKey(
            name: "PK_history",
            schema: "inference",
            table: "history",
            column: "id");
    }
}
