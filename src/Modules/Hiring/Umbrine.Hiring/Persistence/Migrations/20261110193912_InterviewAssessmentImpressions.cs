using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InterviewAssessmentImpressions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Recommendation",
                schema: "hiring",
                table: "interview_reports",
                newName: "ImpressionComment");

            migrationBuilder.AddColumn<string>(
                name: "OpeningDescription",
                schema: "hiring",
                table: "interview_sessions",
                type: "character varying(128000)",
                maxLength: 128000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OverallRating",
                schema: "hiring",
                table: "interview_reports",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequirementGap",
                schema: "hiring",
                table: "interview_report_findings",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OpeningDescription",
                schema: "hiring",
                table: "interview_sessions");

            migrationBuilder.DropColumn(
                name: "OverallRating",
                schema: "hiring",
                table: "interview_reports");

            migrationBuilder.DropColumn(
                name: "RequirementGap",
                schema: "hiring",
                table: "interview_report_findings");

            migrationBuilder.RenameColumn(
                name: "ImpressionComment",
                schema: "hiring",
                table: "interview_reports",
                newName: "Recommendation");
        }
    }
}
