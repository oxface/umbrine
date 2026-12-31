using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InterviewSessionUnresolvedTargets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UnresolvedTargetLevelKey",
                schema: "hiring",
                table: "interview_session_criteria",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_interview_session_criteria_target",
                schema: "hiring",
                table: "interview_session_criteria",
                sql: "(\"TargetLevelKey\" IS NULL OR \"UnresolvedTargetLevelKey\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_interview_session_criteria_target",
                schema: "hiring",
                table: "interview_session_criteria");

            migrationBuilder.DropColumn(
                name: "UnresolvedTargetLevelKey",
                schema: "hiring",
                table: "interview_session_criteria");
        }
    }
}
