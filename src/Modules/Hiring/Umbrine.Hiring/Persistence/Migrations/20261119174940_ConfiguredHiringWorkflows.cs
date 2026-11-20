using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConfiguredHiringWorkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_interview_preparation_materials_interview_preparation_secti~",
                schema: "hiring",
                table: "interview_preparation_materials");

            migrationBuilder.DropForeignKey(
                name: "FK_interview_preparation_sections_interview_preparations_Organ~",
                schema: "hiring",
                table: "interview_preparation_sections");

            migrationBuilder.DropPrimaryKey(
                name: "PK_interview_preparations",
                schema: "hiring",
                table: "interview_preparations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_interview_preparation_sections",
                schema: "hiring",
                table: "interview_preparation_sections");

            migrationBuilder.DropPrimaryKey(
                name: "PK_interview_preparation_materials",
                schema: "hiring",
                table: "interview_preparation_materials");

            migrationBuilder.AddColumn<int>(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_sessions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_preparations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_preparation_sections",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_preparation_materials",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_preparation_conversations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_interview_preparations",
                schema: "hiring",
                table: "interview_preparations",
                columns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_interview_preparation_sections",
                schema: "hiring",
                table: "interview_preparation_sections",
                columns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey", "Key" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_interview_preparation_materials",
                schema: "hiring",
                table: "interview_preparation_materials",
                columns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey", "SectionKey", "Slug" });

            migrationBuilder.CreateTable(
                name: "workflow_revisions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_revisions", x => new { x.OrganizationId, x.TemplateId, x.Revision });
                });

            migrationBuilder.CreateTable(
                name: "opening_workflow_selections",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_workflow_selections", x => new { x.OrganizationId, x.OpeningId });
                    table.ForeignKey(
                        name: "FK_opening_workflow_selections_openings_OrganizationId_Opening~",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_opening_workflow_selections_workflow_revisions_Organization~",
                        columns: x => new { x.OrganizationId, x.TemplateId, x.Revision },
                        principalSchema: "hiring",
                        principalTable: "workflow_revisions",
                        principalColumns: new[] { "OrganizationId", "TemplateId", "Revision" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pipeline_cases",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CoordinatorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    StagePosition = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false),
                    Offer = table.Column<int>(type: "integer", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    HiredName = table.Column<string>(type: "text", nullable: false),
                    HiredEmail = table.Column<string>(type: "text", nullable: true),
                    ExternalReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    AssignmentVersion = table.Column<long>(type: "bigint", nullable: false),
                    ApproverIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pipeline_cases", x => new { x.OrganizationId, x.ConsiderationId });
                    table.ForeignKey(
                        name: "FK_pipeline_cases_considerations_OrganizationId_ConsiderationId",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pipeline_cases_workflow_revisions_OrganizationId_TemplateId~",
                        columns: x => new { x.OrganizationId, x.TemplateId, x.Revision },
                        principalSchema: "hiring",
                        principalTable: "workflow_revisions",
                        principalColumns: new[] { "OrganizationId", "TemplateId", "Revision" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "workflow_stages",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    ApproverRoles = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_stages", x => new { x.OrganizationId, x.TemplateId, x.Revision, x.Position });
                    table.ForeignKey(
                        name: "FK_workflow_stages_workflow_revisions_OrganizationId_TemplateI~",
                        columns: x => new { x.OrganizationId, x.TemplateId, x.Revision },
                        principalSchema: "hiring",
                        principalTable: "workflow_revisions",
                        principalColumns: new[] { "OrganizationId", "TemplateId", "Revision" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pipeline_assessments",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    StagePosition = table.Column<int>(type: "integer", nullable: false),
                    InterviewPosition = table.Column<int>(type: "integer", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessorIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pipeline_assessments", x => new { x.OrganizationId, x.ConsiderationId, x.StagePosition, x.InterviewPosition });
                    table.ForeignKey(
                        name: "FK_pipeline_assessments_interview_sessions_OrganizationId_Sess~",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pipeline_assessments_pipeline_cases_OrganizationId_Consider~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "pipeline_cases",
                        principalColumns: new[] { "OrganizationId", "ConsiderationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pipeline_decisions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    StagePosition = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    EvidenceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EvidenceIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pipeline_decisions", x => new { x.OrganizationId, x.ConsiderationId, x.Version });
                    table.ForeignKey(
                        name: "FK_pipeline_decisions_pipeline_cases_OrganizationId_Considerat~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "pipeline_cases",
                        principalColumns: new[] { "OrganizationId", "ConsiderationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "workflow_interview_activities",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    StagePosition = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    BlueprintName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    TotalMinutes = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_interview_activities", x => new { x.OrganizationId, x.TemplateId, x.Revision, x.StagePosition, x.Position });
                    table.ForeignKey(
                        name: "FK_workflow_interview_activities_workflow_stages_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.TemplateId, x.Revision, x.StagePosition },
                        principalSchema: "hiring",
                        principalTable: "workflow_stages",
                        principalColumns: new[] { "OrganizationId", "TemplateId", "Revision", "Position" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "workflow_interview_sections",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    StagePosition = table.Column<int>(type: "integer", nullable: false),
                    InterviewPosition = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Objective = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Responsibility = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Minutes = table.Column<int>(type: "integer", nullable: true),
                    CriterionSlugs = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_interview_sections", x => new { x.OrganizationId, x.TemplateId, x.Revision, x.StagePosition, x.InterviewPosition, x.Position });
                    table.ForeignKey(
                        name: "FK_workflow_interview_sections_workflow_interview_activities_O~",
                        columns: x => new { x.OrganizationId, x.TemplateId, x.Revision, x.StagePosition, x.InterviewPosition },
                        principalSchema: "hiring",
                        principalTable: "workflow_interview_activities",
                        principalColumns: new[] { "OrganizationId", "TemplateId", "Revision", "StagePosition", "Position" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_opening_workflow_selections_OrganizationId_TemplateId_Revis~",
                schema: "hiring",
                table: "opening_workflow_selections",
                columns: new[] { "OrganizationId", "TemplateId", "Revision" });

            migrationBuilder.CreateIndex(
                name: "IX_pipeline_assessments_OrganizationId_SessionId",
                schema: "hiring",
                table: "pipeline_assessments",
                columns: new[] { "OrganizationId", "SessionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pipeline_cases_OrganizationId_TemplateId_Revision",
                schema: "hiring",
                table: "pipeline_cases",
                columns: new[] { "OrganizationId", "TemplateId", "Revision" });

            migrationBuilder.AddForeignKey(
                name: "FK_interview_preparation_materials_interview_preparation_secti~",
                schema: "hiring",
                table: "interview_preparation_materials",
                columns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey", "SectionKey" },
                principalSchema: "hiring",
                principalTable: "interview_preparation_sections",
                principalColumns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey", "Key" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_interview_preparation_sections_interview_preparations_Organ~",
                schema: "hiring",
                table: "interview_preparation_sections",
                columns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey" },
                principalSchema: "hiring",
                principalTable: "interview_preparations",
                principalColumns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_interview_preparation_materials_interview_preparation_secti~",
                schema: "hiring",
                table: "interview_preparation_materials");

            migrationBuilder.DropForeignKey(
                name: "FK_interview_preparation_sections_interview_preparations_Organ~",
                schema: "hiring",
                table: "interview_preparation_sections");

            migrationBuilder.DropTable(
                name: "opening_workflow_selections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "pipeline_assessments",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "pipeline_decisions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_interview_sections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "pipeline_cases",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_interview_activities",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_stages",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_revisions",
                schema: "hiring");

            migrationBuilder.DropPrimaryKey(
                name: "PK_interview_preparations",
                schema: "hiring",
                table: "interview_preparations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_interview_preparation_sections",
                schema: "hiring",
                table: "interview_preparation_sections");

            migrationBuilder.DropPrimaryKey(
                name: "PK_interview_preparation_materials",
                schema: "hiring",
                table: "interview_preparation_materials");

            migrationBuilder.DropColumn(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_sessions");

            migrationBuilder.DropColumn(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_preparations");

            migrationBuilder.DropColumn(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_preparation_sections");

            migrationBuilder.DropColumn(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_preparation_materials");

            migrationBuilder.DropColumn(
                name: "ActivityKey",
                schema: "hiring",
                table: "interview_preparation_conversations");

            migrationBuilder.AddPrimaryKey(
                name: "PK_interview_preparations",
                schema: "hiring",
                table: "interview_preparations",
                columns: new[] { "OrganizationId", "ConsiderationId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_interview_preparation_sections",
                schema: "hiring",
                table: "interview_preparation_sections",
                columns: new[] { "OrganizationId", "ConsiderationId", "Key" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_interview_preparation_materials",
                schema: "hiring",
                table: "interview_preparation_materials",
                columns: new[] { "OrganizationId", "ConsiderationId", "SectionKey", "Slug" });

            migrationBuilder.AddForeignKey(
                name: "FK_interview_preparation_materials_interview_preparation_secti~",
                schema: "hiring",
                table: "interview_preparation_materials",
                columns: new[] { "OrganizationId", "ConsiderationId", "SectionKey" },
                principalSchema: "hiring",
                principalTable: "interview_preparation_sections",
                principalColumns: new[] { "OrganizationId", "ConsiderationId", "Key" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_interview_preparation_sections_interview_preparations_Organ~",
                schema: "hiring",
                table: "interview_preparation_sections",
                columns: new[] { "OrganizationId", "ConsiderationId" },
                principalSchema: "hiring",
                principalTable: "interview_preparations",
                principalColumns: new[] { "OrganizationId", "ConsiderationId" },
                onDelete: ReferentialAction.Cascade);
        }
    }
}
