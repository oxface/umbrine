using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261230161517_AdoptGloaming040 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "PK_history",
            schema: "time_reporting",
            table: "history");

        migrationBuilder.RenameIndex(
            name: "ix_audit_subject_timeline",
            schema: "time_reporting",
            table: "history",
            newName: "ix_history_subject_timeline");

        migrationBuilder.AddPrimaryKey(
            name: "pk_history",
            schema: "time_reporting",
            table: "history",
            column: "id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropPrimaryKey(
            name: "pk_history",
            schema: "time_reporting",
            table: "history");

        migrationBuilder.RenameIndex(
            name: "ix_history_subject_timeline",
            schema: "time_reporting",
            table: "history",
            newName: "ix_audit_subject_timeline");

        migrationBuilder.AddPrimaryKey(
            name: "PK_history",
            schema: "time_reporting",
            table: "history",
            column: "id");
    }
}
