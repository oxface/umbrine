using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReviewContributionActionableAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ActionableAt",
                schema: "growth",
                table: "review_participants",
                type: "timestamp with time zone",
                nullable: true);

            // Only new work should acquire a new occurrence. Do not redate existing assignments.
            migrationBuilder.AddColumn<bool>(
                name: "ActionabilityPending",
                schema: "growth",
                table: "review_participants",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActionabilityPending",
                schema: "growth",
                table: "review_participants");

            migrationBuilder.DropColumn(
                name: "ActionableAt",
                schema: "growth",
                table: "review_participants");
        }
    }
}
