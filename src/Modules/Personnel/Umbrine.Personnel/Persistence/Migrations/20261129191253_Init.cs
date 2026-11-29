using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "personnel");

            migrationBuilder.CreateTable(
                name: "history",
                schema: "personnel",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actor_kind = table.Column<int>(type: "integer", nullable: false),
                    actor_key = table.Column<string>(type: "text", nullable: true),
                    initiator_kind = table.Column<int>(type: "integer", nullable: true),
                    initiator_key = table.Column<string>(type: "text", nullable: true),
                    source = table.Column<string>(type: "text", nullable: false),
                    action = table.Column<string>(type: "text", nullable: false),
                    subject_type = table.Column<string>(type: "text", nullable: false),
                    subject_key = table.Column<string>(type: "text", nullable: true),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    details = table.Column<JsonElement>(type: "jsonb", nullable: false),
                    reason_code = table.Column<string>(type: "text", nullable: true),
                    tenant_key = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_history", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "onboarding_presets",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Purpose = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DepartureReason = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_onboarding_presets", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "people",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(110)", maxLength: 110, nullable: false, collation: "C"),
                    ImportSourceKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true, collation: "C"),
                    LinkedUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResponsibleHrUserIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DraftEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    DraftName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RecordedEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    RecordedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_people", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "probation_presets",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    DurationDays = table.Column<int>(type: "integer", nullable: false),
                    Plan_DueOffsetDays = table.Column<int>(type: "integer", nullable: false),
                    Plan_Expectations = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Plan_PreparationLeadDays = table.Column<int>(type: "integer", nullable: false),
                    Plan_ProfileRevision = table.Column<int>(type: "integer", nullable: true),
                    Plan_ProfileSlug = table.Column<string>(type: "text", nullable: true),
                    Plan_Scope = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_probation_presets", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "workflow_notification_receipts",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Occurrence = table.Column<long>(type: "bigint", nullable: false),
                    ReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EmailedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EmailLeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    EmailLeaseUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_notification_receipts", x => new { x.OrganizationId, x.RecipientId, x.SubjectId, x.Kind, x.Occurrence });
                });

            migrationBuilder.CreateTable(
                name: "checklist_preset_activities",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PresetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    WorkingDayOffset = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_checklist_preset_activities", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_checklist_preset_activities_onboarding_presets_Organization~",
                        columns: x => new { x.OrganizationId, x.PresetId },
                        principalSchema: "personnel",
                        principalTable: "onboarding_presets",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "absences",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    IsPaid = table.Column<bool>(type: "boolean", nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ApproverUserIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    ApprovedUserIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    ApprovalDecisions = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb"),
                    CoveringUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CoverageDecision = table.Column<int>(type: "integer", nullable: true),
                    CoverageAssignment = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    NotificationOutcomeVersion = table.Column<long>(type: "bigint", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    EndOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Hours = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    StartOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_absences", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_absences_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "affiliation_timelines",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_affiliation_timelines", x => new { x.OrganizationId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_affiliation_timelines_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employment_periods",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ConfirmedStartOn = table.Column<DateOnly>(type: "date", nullable: true),
                    EndOn = table.Column<DateOnly>(type: "date", nullable: true),
                    DepartureReason = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employment_periods", x => new { x.OrganizationId, x.Id });
                    table.UniqueConstraint("AK_employment_periods_OrganizationId_PersonId_Id", x => new { x.OrganizationId, x.PersonId, x.Id });
                    table.ForeignKey(
                        name: "FK_employment_periods_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reporting_timelines",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reporting_timelines", x => new { x.OrganizationId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_reporting_timelines_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_assignments",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    ProfileSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ProfileRevision = table.Column<int>(type: "integer", nullable: false),
                    ProfileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    JobTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CareerLevel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_assignments", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_role_assignments_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "technology_experience",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Technologies = table.Column<string[]>(type: "text[]", nullable: false),
                    TechnologyKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    DeploymentContext = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Provider = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Activity = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    LastUsedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    IsRemoved = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technology_experience", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_technology_experience_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "probation_preset_check_ins",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Day = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_probation_preset_check_ins", x => new { x.OrganizationId, x.OwnerId, x.Id });
                    table.ForeignKey(
                        name: "FK_probation_preset_check_ins_probation_presets_OrganizationId~",
                        columns: x => new { x.OrganizationId, x.OwnerId },
                        principalSchema: "personnel",
                        principalTable: "probation_presets",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "probation_preset_stages",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_probation_preset_stages", x => new { x.OrganizationId, x.OwnerId, x.Id });
                    table.ForeignKey(
                        name: "FK_probation_preset_stages_probation_presets_OrganizationId_Ow~",
                        columns: x => new { x.OrganizationId, x.OwnerId },
                        principalSchema: "personnel",
                        principalTable: "probation_presets",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "affiliations",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportSourceKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true, collation: "C"),
                    DefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PreviousPeriodId = table.Column<Guid>(type: "uuid", nullable: true),
                    PreviousEndsOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_affiliations", x => new { x.OrganizationId, x.PersonId, x.Id });
                    table.ForeignKey(
                        name: "FK_affiliations_affiliation_timelines_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "affiliation_timelines",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "onboarding_cases",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmploymentPeriodId = table.Column<Guid>(type: "uuid", nullable: false),
                    Purpose = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    JoiningOn = table.Column<DateOnly>(type: "date", nullable: false),
                    AccessCutoffToReview = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PresetName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_onboarding_cases", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_onboarding_cases_employment_periods_OrganizationId_PersonId~",
                        columns: x => new { x.OrganizationId, x.PersonId, x.EmploymentPeriodId },
                        principalSchema: "personnel",
                        principalTable: "employment_periods",
                        principalColumns: new[] { "OrganizationId", "PersonId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "probation_cases",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmploymentPeriodId = table.Column<Guid>(type: "uuid", nullable: true),
                    PresetId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartOn = table.Column<DateOnly>(type: "date", nullable: false),
                    OriginalEndOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndOn = table.Column<DateOnly>(type: "date", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false),
                    Outcome = table.Column<int>(type: "integer", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    SupportingReviewId = table.Column<Guid>(type: "uuid", nullable: true),
                    MentorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConsolidatorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    HrNotes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Plan_DueOffsetDays = table.Column<int>(type: "integer", nullable: false),
                    Plan_Expectations = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Plan_PreparationLeadDays = table.Column<int>(type: "integer", nullable: false),
                    Plan_ProfileRevision = table.Column<int>(type: "integer", nullable: true),
                    Plan_ProfileSlug = table.Column<string>(type: "text", nullable: true),
                    Plan_Scope = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_probation_cases", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_probation_cases_employment_periods_OrganizationId_PersonId_~",
                        columns: x => new { x.OrganizationId, x.PersonId, x.EmploymentPeriodId },
                        principalSchema: "personnel",
                        principalTable: "employment_periods",
                        principalColumns: new[] { "OrganizationId", "PersonId", "Id" });
                    table.ForeignKey(
                        name: "FK_probation_cases_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_probation_cases_probation_presets_OrganizationId_PresetId",
                        columns: x => new { x.OrganizationId, x.PresetId },
                        principalSchema: "personnel",
                        principalTable: "probation_presets",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reporting_lines",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportSourceKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true, collation: "C"),
                    ManagerId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PreviousPeriodId = table.Column<Guid>(type: "uuid", nullable: true),
                    PreviousEndsOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reporting_lines", x => new { x.OrganizationId, x.PersonId, x.Id });
                    table.ForeignKey(
                        name: "FK_reporting_lines_people_OrganizationId_ManagerId",
                        columns: x => new { x.OrganizationId, x.ManagerId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reporting_lines_reporting_timelines_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "reporting_timelines",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "checklist_draft_conversations",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "json", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_checklist_draft_conversations", x => new { x.OrganizationId, x.CaseId, x.OwnerId });
                    table.ForeignKey(
                        name: "FK_checklist_draft_conversations_onboarding_cases_Organization~",
                        columns: x => new { x.OrganizationId, x.CaseId },
                        principalSchema: "personnel",
                        principalTable: "onboarding_cases",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "onboarding_activities",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    AssigneeId = table.Column<Guid>(type: "uuid", nullable: true),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    PresetWorkingDayOffset = table.Column<int>(type: "integer", nullable: true),
                    ProposedDueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AssignmentOpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AssignmentOccurrence = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_onboarding_activities", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_onboarding_activities_onboarding_cases_OrganizationId_CaseId",
                        columns: x => new { x.OrganizationId, x.CaseId },
                        principalSchema: "personnel",
                        principalTable: "onboarding_cases",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "probation_case_check_ins",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Day = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_probation_case_check_ins", x => new { x.OrganizationId, x.OwnerId, x.Id });
                    table.ForeignKey(
                        name: "FK_probation_case_check_ins_probation_cases_OrganizationId_Own~",
                        columns: x => new { x.OrganizationId, x.OwnerId },
                        principalSchema: "personnel",
                        principalTable: "probation_cases",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "probation_case_stages",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_probation_case_stages", x => new { x.OrganizationId, x.OwnerId, x.Id });
                    table.ForeignKey(
                        name: "FK_probation_case_stages_probation_cases_OrganizationId_OwnerId",
                        columns: x => new { x.OrganizationId, x.OwnerId },
                        principalSchema: "personnel",
                        principalTable: "probation_cases",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_absences_OrganizationId_PersonId",
                schema: "personnel",
                table: "absences",
                columns: new[] { "OrganizationId", "PersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_affiliations_OrganizationId_DefinitionId",
                schema: "personnel",
                table: "affiliations",
                columns: new[] { "OrganizationId", "DefinitionId" });

            migrationBuilder.CreateIndex(
                name: "ux_affiliations_import_source_key",
                schema: "personnel",
                table: "affiliations",
                columns: new[] { "OrganizationId", "ImportSourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_checklist_preset_activities_OrganizationId_PresetId_Position",
                schema: "personnel",
                table: "checklist_preset_activities",
                columns: new[] { "OrganizationId", "PresetId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_employment_periods_OrganizationId_PersonId",
                schema: "personnel",
                table: "employment_periods",
                columns: new[] { "OrganizationId", "PersonId" },
                unique: true,
                filter: "\"EndOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employment_periods_OrganizationId_SourceId",
                schema: "personnel",
                table: "employment_periods",
                columns: new[] { "OrganizationId", "SourceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_audit_subject_timeline",
                schema: "personnel",
                table: "history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_activities_OrganizationId_AssigneeId_DueOn",
                schema: "personnel",
                table: "onboarding_activities",
                columns: new[] { "OrganizationId", "AssigneeId", "DueOn" },
                filter: "\"CompletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_activities_OrganizationId_CaseId",
                schema: "personnel",
                table: "onboarding_activities",
                columns: new[] { "OrganizationId", "CaseId" });

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_cases_OrganizationId_EmploymentPeriodId_Purpose",
                schema: "personnel",
                table: "onboarding_cases",
                columns: new[] { "OrganizationId", "EmploymentPeriodId", "Purpose" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_cases_OrganizationId_PersonId_EmploymentPeriodId",
                schema: "personnel",
                table: "onboarding_cases",
                columns: new[] { "OrganizationId", "PersonId", "EmploymentPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_onboarding_cases_OrganizationId_PersonId_State",
                schema: "personnel",
                table: "onboarding_cases",
                columns: new[] { "OrganizationId", "PersonId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_people_OrganizationId_Slug",
                schema: "personnel",
                table: "people",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_people_import_source_key",
                schema: "personnel",
                table: "people",
                columns: new[] { "OrganizationId", "ImportSourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_people_linked_account",
                schema: "personnel",
                table: "people",
                columns: new[] { "OrganizationId", "LinkedUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "EmploymentPeriodId" },
                unique: true,
                filter: "\"EmploymentPeriodId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_PersonId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "PersonId" },
                unique: true,
                filter: "\"State\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_PersonId_EmploymentPeriodId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "PersonId", "EmploymentPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_PersonId_StartOn",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "PersonId", "StartOn" });

            migrationBuilder.CreateIndex(
                name: "IX_probation_cases_OrganizationId_PresetId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "PresetId" });

            migrationBuilder.CreateIndex(
                name: "IX_probation_presets_OrganizationId_Name",
                schema: "personnel",
                table: "probation_presets",
                columns: new[] { "OrganizationId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_reporting_lines_OrganizationId_ManagerId",
                schema: "personnel",
                table: "reporting_lines",
                columns: new[] { "OrganizationId", "ManagerId" });

            migrationBuilder.CreateIndex(
                name: "ux_reporting_lines_import_source_key",
                schema: "personnel",
                table: "reporting_lines",
                columns: new[] { "OrganizationId", "ImportSourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_assignments_OrganizationId_PersonId_Position",
                schema: "personnel",
                table: "role_assignments",
                columns: new[] { "OrganizationId", "PersonId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_technology_experience_OrganizationId_PersonId",
                schema: "personnel",
                table: "technology_experience",
                columns: new[] { "OrganizationId", "PersonId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "absences",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "affiliations",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "checklist_draft_conversations",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "checklist_preset_activities",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "history",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "onboarding_activities",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "probation_case_check_ins",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "probation_case_stages",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "probation_preset_check_ins",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "probation_preset_stages",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "reporting_lines",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "role_assignments",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "technology_experience",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "workflow_notification_receipts",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "affiliation_timelines",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "onboarding_presets",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "onboarding_cases",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "probation_cases",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "reporting_timelines",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "employment_periods",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "probation_presets",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "people",
                schema: "personnel");
        }
    }
}
