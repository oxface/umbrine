using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InterviewSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "interview_sessions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CandidateName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OpeningName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TotalMinutes = table.Column<int>(type: "integer", nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PreparationVersion = table.Column<long>(type: "bigint", nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SharedContext = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_sessions", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_sessions_considerations_OrganizationId_Considerat~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_notes",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    GeneralNotes = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_notes", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_notes_interview_sessions_OrganizationId_SessionId",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_session_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    TargetLevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AssessmentNotes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_session_criteria", x => new { x.OrganizationId, x.SessionId, x.Slug });
                    table.ForeignKey(
                        name: "FK_interview_session_criteria_interview_sessions_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_session_participants",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SharedUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_session_participants", x => new { x.OrganizationId, x.SessionId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_interview_session_participants_interview_sessions_Organizat~",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_session_sections",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Objective = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Responsibility = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Minutes = table.Column<int>(type: "integer", nullable: true),
                    DeliveryNotes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    CriterionSlugs = table.Column<string[]>(type: "text[]", nullable: false),
                    ParticipantIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_session_sections", x => new { x.OrganizationId, x.SessionId, x.Key });
                    table.ForeignKey(
                        name: "FK_interview_session_sections_interview_sessions_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_evidence",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    NotesId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    MaterialSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Text = table.Column<string>(type: "character varying(32000)", maxLength: 32000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_evidence", x => new { x.OrganizationId, x.NotesId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_evidence_interview_notes_OrganizationId_NotesId",
                        columns: x => new { x.OrganizationId, x.NotesId },
                        principalSchema: "hiring",
                        principalTable: "interview_notes",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_session_rubric_levels",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_session_rubric_levels", x => new { x.OrganizationId, x.SessionId, x.CriterionSlug, x.Key });
                    table.ForeignKey(
                        name: "FK_interview_session_rubric_levels_interview_session_criteria_~",
                        columns: x => new { x.OrganizationId, x.SessionId, x.CriterionSlug },
                        principalSchema: "hiring",
                        principalTable: "interview_session_criteria",
                        principalColumns: new[] { "OrganizationId", "SessionId", "Slug" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_session_materials",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsBackup = table.Column<bool>(type: "boolean", nullable: false),
                    Rationale = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_session_materials", x => new { x.OrganizationId, x.SessionId, x.SectionKey, x.Slug });
                    table.ForeignKey(
                        name: "FK_interview_session_materials_interview_content_revisions_Org~",
                        columns: x => new { x.OrganizationId, x.ItemId, x.Revision },
                        principalSchema: "hiring",
                        principalTable: "interview_content_revisions",
                        principalColumns: new[] { "OrganizationId", "ItemId", "Number" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_interview_session_materials_interview_session_sections_Orga~",
                        columns: x => new { x.OrganizationId, x.SessionId, x.SectionKey },
                        principalSchema: "hiring",
                        principalTable: "interview_session_sections",
                        principalColumns: new[] { "OrganizationId", "SessionId", "Key" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_interview_notes_OrganizationId_SessionId_OwnerId",
                schema: "hiring",
                table: "interview_notes",
                columns: new[] { "OrganizationId", "SessionId", "OwnerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_interview_session_materials_OrganizationId_ItemId_Revision",
                schema: "hiring",
                table: "interview_session_materials",
                columns: new[] { "OrganizationId", "ItemId", "Revision" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_session_participants_OrganizationId_SharedUserId",
                schema: "hiring",
                table: "interview_session_participants",
                columns: new[] { "OrganizationId", "SharedUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_sessions_OrganizationId_ConsiderationId",
                schema: "hiring",
                table: "interview_sessions",
                columns: new[] { "OrganizationId", "ConsiderationId" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_sessions_OrganizationId_OwnerId_StartedAt",
                schema: "hiring",
                table: "interview_sessions",
                columns: new[] { "OrganizationId", "OwnerId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_sessions_OrganizationId_Slug",
                schema: "hiring",
                table: "interview_sessions",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "interview_evidence",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_session_materials",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_session_participants",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_session_rubric_levels",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_notes",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_session_sections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_session_criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_sessions",
                schema: "hiring");
        }
    }
}
