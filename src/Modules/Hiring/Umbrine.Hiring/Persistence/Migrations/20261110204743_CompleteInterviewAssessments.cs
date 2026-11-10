using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CompleteInterviewAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Revision",
                schema: "hiring",
                table: "interview_reports",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "State",
                schema: "hiring",
                table: "interview_reports",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Draft");

            migrationBuilder.CreateTable(
                name: "interview_report_completions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OverallRating = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Summary = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ImpressionComment = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OrganizationMethod = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    PersonalMethod = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_report_completions", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_report_completions_interview_reports_Organization~",
                        columns: x => new { x.OrganizationId, x.ReportId },
                        principalSchema: "hiring",
                        principalTable: "interview_reports",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_report_completion_findings",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompletionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Evidence = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Comment = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    RequirementGap = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    SourceKeys = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_report_completion_findings", x => new { x.OrganizationId, x.CompletionId, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_interview_report_completion_findings_interview_report_compl~",
                        columns: x => new { x.OrganizationId, x.CompletionId },
                        principalSchema: "hiring",
                        principalTable: "interview_report_completions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_report_completion_sources",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompletionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Text = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_report_completion_sources", x => new { x.OrganizationId, x.CompletionId, x.Key });
                    table.ForeignKey(
                        name: "FK_interview_report_completion_sources_interview_report_comple~",
                        columns: x => new { x.OrganizationId, x.CompletionId },
                        principalSchema: "hiring",
                        principalTable: "interview_report_completions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_interview_report_completions_OrganizationId_ReportId_Revisi~",
                schema: "hiring",
                table: "interview_report_completions",
                columns: new[] { "OrganizationId", "ReportId", "Revision" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "interview_report_completion_findings",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_report_completion_sources",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_report_completions",
                schema: "hiring");

            migrationBuilder.DropColumn(
                name: "Revision",
                schema: "hiring",
                table: "interview_reports");

            migrationBuilder.DropColumn(
                name: "State",
                schema: "hiring",
                table: "interview_reports");
        }
    }
}
