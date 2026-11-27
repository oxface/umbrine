using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HiringAssignmentTimes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CoordinatorAssignedAt",
                schema: "hiring",
                table: "opening_preparations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReviewerAssignedAt",
                schema: "hiring",
                table: "opening_preparations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SharedAt",
                schema: "hiring",
                table: "interview_session_participants",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CoordinatorAssignedAt",
                schema: "hiring",
                table: "opening_preparations");

            migrationBuilder.DropColumn(
                name: "ReviewerAssignedAt",
                schema: "hiring",
                table: "opening_preparations");

            migrationBuilder.DropColumn(
                name: "SharedAt",
                schema: "hiring",
                table: "interview_session_participants");
        }
    }
}
