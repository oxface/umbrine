using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AccountLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LinkedUserId",
                schema: "personnel",
                table: "people",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_people_linked_account",
                schema: "personnel",
                table: "people",
                columns: new[] { "OrganizationId", "LinkedUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_people_linked_account",
                schema: "personnel",
                table: "people");

            migrationBuilder.DropColumn(
                name: "LinkedUserId",
                schema: "personnel",
                table: "people");
        }
    }
}
