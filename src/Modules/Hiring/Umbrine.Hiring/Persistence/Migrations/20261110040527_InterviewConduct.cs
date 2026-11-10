using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InterviewConduct : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ClockStatus",
                schema: "hiring",
                table: "interview_sessions",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "interview_time_slices",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    MaterialSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_time_slices", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_time_slices_interview_sessions_OrganizationId_Ses~",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_interview_time_slices_OrganizationId_SessionId",
                schema: "hiring",
                table: "interview_time_slices",
                columns: new[] { "OrganizationId", "SessionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "interview_time_slices",
                schema: "hiring");

            migrationBuilder.DropColumn(
                name: "ClockStatus",
                schema: "hiring",
                table: "interview_sessions");
        }
    }
}
