using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConversationalInterviewPreparation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DiscussionGuide",
                schema: "hiring",
                table: "interview_session_materials",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "PlannedMinutes",
                schema: "hiring",
                table: "interview_session_materials",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DiscussionGuide",
                schema: "hiring",
                table: "interview_preparation_materials",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "PlannedMinutes",
                schema: "hiring",
                table: "interview_preparation_materials",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "organization_interview_methods",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Instructions = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_interview_methods", x => x.OrganizationId);
                });

            migrationBuilder.CreateTable(
                name: "personal_interview_methods",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Instructions = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personal_interview_methods", x => new { x.OrganizationId, x.OwnerId });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_interview_methods",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "personal_interview_methods",
                schema: "hiring");

            migrationBuilder.DropColumn(
                name: "DiscussionGuide",
                schema: "hiring",
                table: "interview_session_materials");

            migrationBuilder.DropColumn(
                name: "PlannedMinutes",
                schema: "hiring",
                table: "interview_session_materials");

            migrationBuilder.DropColumn(
                name: "DiscussionGuide",
                schema: "hiring",
                table: "interview_preparation_materials");

            migrationBuilder.DropColumn(
                name: "PlannedMinutes",
                schema: "hiring",
                table: "interview_preparation_materials");
        }
    }
}
