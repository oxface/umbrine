using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HiringOpeningInterviewKit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "workflow_interview_questions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    StagePosition = table.Column<int>(type: "integer", nullable: false),
                    InterviewPosition = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    QuestionRevision = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_interview_questions", x => new { x.OrganizationId, x.TemplateId, x.Revision, x.StagePosition, x.InterviewPosition, x.Position });
                    table.ForeignKey(
                        name: "FK_workflow_interview_questions_workflow_interview_activities_~",
                        columns: x => new { x.OrganizationId, x.TemplateId, x.Revision, x.StagePosition, x.InterviewPosition },
                        principalSchema: "hiring",
                        principalTable: "workflow_interview_activities",
                        principalColumns: new[] { "OrganizationId", "TemplateId", "Revision", "StagePosition", "Position" },
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "workflow_interview_questions",
                schema: "hiring");
        }
    }
}
