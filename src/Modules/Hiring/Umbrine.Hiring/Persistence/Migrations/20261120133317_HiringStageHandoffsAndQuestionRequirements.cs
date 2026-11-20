using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HiringStageHandoffsAndQuestionRequirements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "RequiresLibraryQuestion",
                schema: "hiring",
                table: "workflow_interview_activities",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "RequiredAssessorCount",
                schema: "hiring",
                table: "workflow_interview_activities",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "HandoffNotes",
                schema: "hiring",
                table: "pipeline_decisions",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequiresLibraryQuestion",
                schema: "hiring",
                table: "workflow_interview_activities");

            migrationBuilder.DropColumn(
                name: "RequiredAssessorCount",
                schema: "hiring",
                table: "workflow_interview_activities");

            migrationBuilder.DropColumn(
                name: "HandoffNotes",
                schema: "hiring",
                table: "pipeline_decisions");
        }
    }
}
