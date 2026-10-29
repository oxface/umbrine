using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GloamingAgentPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "At",
                schema: "hiring",
                table: "conversation_entries",
                newName: "OccurredAt");

            migrationBuilder.AlterColumn<string>(
                name: "SessionKey",
                schema: "hiring",
                table: "agent_history",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OccurredAt",
                schema: "hiring",
                table: "conversation_entries",
                newName: "At");

            migrationBuilder.AlterColumn<string>(
                name: "SessionKey",
                schema: "hiring",
                table: "agent_history",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);
        }
    }
}
