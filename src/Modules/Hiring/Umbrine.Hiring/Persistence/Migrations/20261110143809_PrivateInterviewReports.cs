using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PrivateInterviewReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "interview_report_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    NativeSessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    InputSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_report_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_report_conversations_interview_sessions_Organizat~",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_reports",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Summary = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Recommendation = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IncludeGeneralNotes = table.Column<bool>(type: "boolean", nullable: false),
                    TranscriptText = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    EvidenceIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_reports", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_reports_interview_sessions_OrganizationId_Session~",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_report_findings",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Evidence = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Comment = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    SourceKeys = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_report_findings", x => new { x.OrganizationId, x.ReportId, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_interview_report_findings_interview_reports_OrganizationId_~",
                        columns: x => new { x.OrganizationId, x.ReportId },
                        principalSchema: "hiring",
                        principalTable: "interview_reports",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_interview_report_conversations_OrganizationId_SessionId_Own~",
                schema: "hiring",
                table: "interview_report_conversations",
                columns: new[] { "OrganizationId", "SessionId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_reports_OrganizationId_SessionId_OwnerId",
                schema: "hiring",
                table: "interview_reports",
                columns: new[] { "OrganizationId", "SessionId", "OwnerId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "interview_report_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_report_findings",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_reports",
                schema: "hiring");
        }
    }
}
