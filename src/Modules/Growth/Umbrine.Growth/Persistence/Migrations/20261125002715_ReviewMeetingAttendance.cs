using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReviewMeetingAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "MeetingAttendanceVersion",
                schema: "growth",
                table: "performance_reviews",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<Guid[]>(
                name: "MeetingAttendeeUserIds",
                schema: "growth",
                table: "performance_reviews",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MeetingAttendanceVersion",
                schema: "growth",
                table: "performance_reviews");

            migrationBuilder.DropColumn(
                name: "MeetingAttendeeUserIds",
                schema: "growth",
                table: "performance_reviews");
        }
    }
}
