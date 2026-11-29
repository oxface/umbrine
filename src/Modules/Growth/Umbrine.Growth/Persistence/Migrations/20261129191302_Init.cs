using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "growth");

            migrationBuilder.CreateTable(
                name: "agent_checkpoints",
                schema: "growth",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConversationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: false),
                    SessionId = table.Column<string>(type: "text", nullable: false),
                    ParentId = table.Column<string>(type: "text", nullable: true),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    Payload = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agent_checkpoints", x => new { x.PartitionKey, x.ConversationKey, x.CheckpointId });
                });

            migrationBuilder.CreateTable(
                name: "agent_history",
                schema: "growth",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConversationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Id = table.Column<string>(type: "text", nullable: false),
                    AgentKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SessionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ParentId = table.Column<string>(type: "text", nullable: true),
                    Messages = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agent_history", x => new { x.PartitionKey, x.ConversationKey, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "assessor_capability_profiles",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessor_capability_profiles", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "conversation_entries",
                schema: "growth",
                columns: table => new
                {
                    PartitionKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ConversationKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    Payload = table.Column<string>(type: "text", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversation_entries", x => new { x.PartitionKey, x.ConversationKey, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "experience_entries",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Context = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Frequency = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Responsibilities = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_experience_entries", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "experience_policies",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    ActiveMonthsPerXp = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_experience_policies", x => new { x.OrganizationId, x.Revision });
                });

            migrationBuilder.CreateTable(
                name: "first_review_targets",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_first_review_targets", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "historical_assessments",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AsOf = table.Column<DateOnly>(type: "date", nullable: true),
                    PersonName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CurrentPosition = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TargetPosition = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Context = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    SourceName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    SourceReference = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    SourceSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SourceText = table.Column<string>(type: "character varying(1000000)", maxLength: 1000000, nullable: false),
                    Notes = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historical_assessments", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "history",
                schema: "growth",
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
                name: "performance_reviews",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PersonName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Reason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    IsPartial = table.Column<bool>(type: "boolean", nullable: false),
                    EmployeePreparationPrivate = table.Column<bool>(type: "boolean", nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ExperiencePolicy = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    CurrentProfile = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    TargetProfile = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    ConsolidatorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CoordinatorUserIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    MeetingAttendeeUserIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    MeetingAttendanceVersion = table.Column<long>(type: "bigint", nullable: false),
                    ActiveStage = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SourceVersion = table.Column<long>(type: "bigint", nullable: false),
                    ConsolidationVersion = table.Column<long>(type: "bigint", nullable: false),
                    DecisionWorkVersion = table.Column<long>(type: "bigint", nullable: false),
                    OverallConclusion = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ConsolidationInputStamp = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_reviews", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "planning_draft_conversations",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapId = table.Column<Guid>(type: "uuid", nullable: true),
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ProfileSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SelectedRequirements = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "text", nullable: false),
                    Model = table.Column<string>(type: "text", nullable: false),
                    Deployment = table.Column<string>(type: "text", nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    Proposal = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_planning_draft_conversations", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "review_cadence_choices",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_cadence_choices", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "review_meeting_plans",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlannerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlannedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_meeting_plans", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "review_notification_receipts",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Occurrence = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReadAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EmailedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EmailLeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    EmailLeaseUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_notification_receipts", x => new { x.OrganizationId, x.RecipientId, x.Kind, x.SubjectId, x.Occurrence });
                });

            migrationBuilder.CreateTable(
                name: "review_recurrence_settings",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    IntervalMonths = table.Column<int>(type: "integer", nullable: false),
                    PreparationLeadMonths = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CareerLevelsJson = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_recurrence_settings", x => x.OrganizationId);
                });

            migrationBuilder.CreateTable(
                name: "roadmap_participant_sets",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_participant_sets", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "roadmaps",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    State = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Content = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmaps", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "skills",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    DraftNumber = table.Column<int>(type: "integer", nullable: true),
                    PublishedNumber = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skills", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "tags",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Group = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedGroup = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tags", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "target_profiles",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DraftNumber = table.Column<int>(type: "integer", nullable: true),
                    PublishedNumber = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_target_profiles", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "experience_evidence",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Label = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Url = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    SuppliedText = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_experience_evidence", x => new { x.OrganizationId, x.EntryId, x.Position });
                    table.ForeignKey(
                        name: "FK_experience_evidence_experience_entries_OrganizationId_Entry~",
                        columns: x => new { x.OrganizationId, x.EntryId },
                        principalSchema: "growth",
                        principalTable: "experience_entries",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_conclusions",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    ParticipantKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Section = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Text = table.Column<string>(type: "character varying(64000)", maxLength: 64000, nullable: false),
                    SourceLocation = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_conclusions", x => new { x.OrganizationId, x.AssessmentId, x.Key });
                    table.ForeignKey(
                        name: "FK_assessment_conclusions_historical_assessments_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.AssessmentId },
                        principalSchema: "growth",
                        principalTable: "historical_assessments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_participants",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_participants", x => new { x.OrganizationId, x.AssessmentId, x.Key });
                    table.ForeignKey(
                        name: "FK_assessment_participants_historical_assessments_Organization~",
                        columns: x => new { x.OrganizationId, x.AssessmentId },
                        principalSchema: "growth",
                        principalTable: "historical_assessments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_reported_summaries",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Category = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Exceeds = table.Column<int>(type: "integer", nullable: false),
                    Meets = table.Column<int>(type: "integer", nullable: false),
                    Below = table.Column<int>(type: "integer", nullable: false),
                    Unassessed = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_reported_summaries", x => new { x.OrganizationId, x.AssessmentId, x.Position });
                    table.ForeignKey(
                        name: "FK_assessment_reported_summaries_historical_assessments_Organi~",
                        columns: x => new { x.OrganizationId, x.AssessmentId },
                        principalSchema: "growth",
                        principalTable: "historical_assessments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_skills",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    SourceLocation = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Category = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SkillName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RequiredLevel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AssessedLevel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RubricReference = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Narrative = table.Column<string>(type: "character varying(64000)", maxLength: 64000, nullable: false),
                    PreviousFindings = table.Column<string>(type: "character varying(64000)", maxLength: 64000, nullable: false),
                    NewEvidence = table.Column<string>(type: "character varying(64000)", maxLength: 64000, nullable: false),
                    RemainingGaps = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    LevelOrder = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_skills", x => new { x.OrganizationId, x.AssessmentId, x.Key });
                    table.ForeignKey(
                        name: "FK_assessment_skills_historical_assessments_OrganizationId_Ass~",
                        columns: x => new { x.OrganizationId, x.AssessmentId },
                        principalSchema: "growth",
                        principalTable: "historical_assessments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "historical_baselines",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentVersion = table.Column<long>(type: "bigint", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonName = table.Column<string>(type: "text", nullable: false),
                    RequestedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceSkillKey = table.Column<string>(type: "text", nullable: false),
                    SourceName = table.Column<string>(type: "text", nullable: false),
                    AssessedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    SourceSkillName = table.Column<string>(type: "text", nullable: false),
                    SourceRating = table.Column<string>(type: "text", nullable: false),
                    EvidenceJson = table.Column<string>(type: "jsonb", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    SkillSlug = table.Column<string>(type: "text", nullable: true),
                    SkillName = table.Column<string>(type: "text", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: true),
                    LevelKey = table.Column<string>(type: "text", nullable: true),
                    LevelLabel = table.Column<string>(type: "text", nullable: true),
                    ConfirmedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ConfirmedByName = table.Column<string>(type: "text", nullable: true),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_historical_baselines", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_historical_baselines_historical_assessments_OrganizationId_~",
                        columns: x => new { x.OrganizationId, x.AssessmentId },
                        principalSchema: "growth",
                        principalTable: "historical_assessments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessor_capability_evidence",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    SkillName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessor_capability_evidence", x => new { x.OrganizationId, x.PersonId, x.Kind, x.SourceId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_assessor_capability_evidence_assessor_capability_profiles_O~",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "growth",
                        principalTable: "assessor_capability_profiles",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_assessor_capability_evidence_performance_reviews_Organizati~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "confirmed_experience",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_confirmed_experience", x => new { x.OrganizationId, x.ReviewId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_confirmed_experience_performance_reviews_OrganizationId_Rev~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "performance_review_requests",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DecisionReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_review_requests", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_performance_review_requests_performance_reviews_Organizatio~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_consolidated_findings",
                schema: "growth",
                columns: table => new
                {
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Narrative = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    AssessedPointKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    DeferralReason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    LevelDecision = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Basis = table.Column<int>(type: "integer", nullable: false),
                    PriorSourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExperienceConfirmation = table.Column<JsonDocument>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_consolidated_findings", x => new { x.OrganizationId, x.ReviewId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_review_consolidated_findings_performance_reviews_Organizati~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_coverage_reports",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_coverage_reports", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_coverage_reports_performance_reviews_OrganizationId_~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_draft_conversations",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "text", nullable: false),
                    Model = table.Column<string>(type: "text", nullable: false),
                    Deployment = table.Column<string>(type: "text", nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    Proposal = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    CoverageSource = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_draft_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_draft_conversations_performance_reviews_Organization~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_events",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    ParticipantIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    SkillSlugs = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_events", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_events_performance_reviews_OrganizationId_ReviewId",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_level_outcomes",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LevelLabel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    IsWithdrawn = table.Column<bool>(type: "boolean", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_level_outcomes", x => new { x.OrganizationId, x.ReviewId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_review_level_outcomes_performance_reviews_OrganizationId_Re~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_scope",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    TargetLevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PointKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    Definition = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    Classification = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_scope", x => new { x.OrganizationId, x.ReviewId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_review_scope_performance_reviews_OrganizationId_ReviewId",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_sources",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginKey = table.Column<string>(type: "text", nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_sources", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_sources_performance_reviews_OrganizationId_ReviewId",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_stages",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    WasDisclosed = table.Column<bool>(type: "boolean", nullable: false),
                    DisclosedSubmissionIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_stages", x => new { x.OrganizationId, x.ReviewId, x.Key });
                    table.ForeignKey(
                        name: "FK_review_stages_performance_reviews_OrganizationId_ReviewId",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "roadmap_participants",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ParticipantPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_participants", x => new { x.OrganizationId, x.PersonId, x.UserId, x.Kind });
                    table.ForeignKey(
                        name: "FK_roadmap_participants_roadmap_participant_sets_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "growth",
                        principalTable: "roadmap_participant_sets",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "roadmap_assessor_sets",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_assessor_sets", x => new { x.OrganizationId, x.RoadmapId });
                    table.ForeignKey(
                        name: "FK_roadmap_assessor_sets_roadmaps_OrganizationId_RoadmapId",
                        columns: x => new { x.OrganizationId, x.RoadmapId },
                        principalSchema: "growth",
                        principalTable: "roadmaps",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "roadmap_objectives",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapId = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletionDescription = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    CancellationReason = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    PendingCancellationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Content = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_objectives", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_roadmap_objectives_roadmaps_OrganizationId_RoadmapId",
                        columns: x => new { x.OrganizationId, x.RoadmapId },
                        principalSchema: "growth",
                        principalTable: "roadmaps",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessor_capability_skills",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessor_capability_skills", x => new { x.OrganizationId, x.PersonId, x.SkillId });
                    table.ForeignKey(
                        name: "FK_assessor_capability_skills_assessor_capability_profiles_Org~",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "growth",
                        principalTable: "assessor_capability_profiles",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_assessor_capability_skills_skills_OrganizationId_SkillId",
                        columns: x => new { x.OrganizationId, x.SkillId },
                        principalSchema: "growth",
                        principalTable: "skills",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "experience_skills",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SkillName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ActiveMonths = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_experience_skills", x => new { x.OrganizationId, x.EntryId, x.Position });
                    table.ForeignKey(
                        name: "FK_experience_skills_experience_entries_OrganizationId_EntryId",
                        columns: x => new { x.OrganizationId, x.EntryId },
                        principalSchema: "growth",
                        principalTable: "experience_entries",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_experience_skills_skills_OrganizationId_SkillId",
                        columns: x => new { x.OrganizationId, x.SkillId },
                        principalSchema: "growth",
                        principalTable: "skills",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "skill_revisions",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    SourceText = table.Column<string>(type: "character varying(1000000)", maxLength: 1000000, nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_revisions", x => new { x.OrganizationId, x.SkillId, x.Number });
                    table.ForeignKey(
                        name: "FK_skill_revisions_skills_OrganizationId_SkillId",
                        columns: x => new { x.OrganizationId, x.SkillId },
                        principalSchema: "growth",
                        principalTable: "skills",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessor_capability_tags",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    TagId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessor_capability_tags", x => new { x.OrganizationId, x.PersonId, x.TagId });
                    table.ForeignKey(
                        name: "FK_assessor_capability_tags_assessor_capability_profiles_Organ~",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "growth",
                        principalTable: "assessor_capability_profiles",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_assessor_capability_tags_tags_OrganizationId_TagId",
                        columns: x => new { x.OrganizationId, x.TagId },
                        principalSchema: "growth",
                        principalTable: "tags",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "skill_tags",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    TagId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_tags", x => new { x.OrganizationId, x.SkillId, x.TagId });
                    table.ForeignKey(
                        name: "FK_skill_tags_skills_OrganizationId_SkillId",
                        columns: x => new { x.OrganizationId, x.SkillId },
                        principalSchema: "growth",
                        principalTable: "skills",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_skill_tags_tags_OrganizationId_TagId",
                        columns: x => new { x.OrganizationId, x.TagId },
                        principalSchema: "growth",
                        principalTable: "tags",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "target_profile_revisions",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    SourceText = table.Column<string>(type: "character varying(1000000)", maxLength: 1000000, nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_target_profile_revisions", x => new { x.OrganizationId, x.ProfileId, x.Number });
                    table.ForeignKey(
                        name: "FK_target_profile_revisions_target_profiles_OrganizationId_Pro~",
                        columns: x => new { x.OrganizationId, x.ProfileId },
                        principalSchema: "growth",
                        principalTable: "target_profiles",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_experience_claims",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Xp = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Scope = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Evidence = table.Column<string>(type: "character varying(64000)", maxLength: 64000, nullable: false),
                    SourceLocation = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_experience_claims", x => new { x.OrganizationId, x.AssessmentId, x.SkillKey, x.Key });
                    table.ForeignKey(
                        name: "FK_assessment_experience_claims_assessment_skills_Organization~",
                        columns: x => new { x.OrganizationId, x.AssessmentId, x.SkillKey },
                        principalSchema: "growth",
                        principalTable: "assessment_skills",
                        principalColumns: new[] { "OrganizationId", "AssessmentId", "Key" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_skill_contributions",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ParticipantKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    AssessedLevel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Narrative = table.Column<string>(type: "character varying(64000)", maxLength: 64000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_skill_contributions", x => new { x.OrganizationId, x.AssessmentId, x.SkillKey, x.ParticipantKey });
                    table.ForeignKey(
                        name: "FK_assessment_skill_contributions_assessment_skills_Organizati~",
                        columns: x => new { x.OrganizationId, x.AssessmentId, x.SkillKey },
                        principalSchema: "growth",
                        principalTable: "assessment_skills",
                        principalColumns: new[] { "OrganizationId", "AssessmentId", "Key" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_participants",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    StageKey = table.Column<string>(type: "character varying(100)", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Required = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    NeedsRevision = table.Column<bool>(type: "boolean", nullable: false),
                    AfterDisclosure = table.Column<bool>(type: "boolean", nullable: false),
                    IsSelfAssessment = table.Column<bool>(type: "boolean", nullable: false),
                    RequestedSkills = table.Column<string[]>(type: "text[]", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OverallConclusion = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_participants", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_participants_performance_reviews_OrganizationId_Revi~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_review_participants_review_stages_OrganizationId_ReviewId_S~",
                        columns: x => new { x.OrganizationId, x.ReviewId, x.StageKey },
                        principalSchema: "growth",
                        principalTable: "review_stages",
                        principalColumns: new[] { "OrganizationId", "ReviewId", "Key" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "roadmap_assessors",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_assessors", x => new { x.OrganizationId, x.RoadmapId, x.UserId });
                    table.ForeignKey(
                        name: "FK_roadmap_assessors_roadmap_assessor_sets_OrganizationId_Road~",
                        columns: x => new { x.OrganizationId, x.RoadmapId },
                        principalSchema: "growth",
                        principalTable: "roadmap_assessor_sets",
                        principalColumns: new[] { "OrganizationId", "RoadmapId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "objective_assistance_conversations",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Proposal = table.Column<string>(type: "jsonb", nullable: true),
                    Requirements = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_assistance_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_objective_assistance_conversations_roadmap_objectives_Organ~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "objective_assistance_results",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AppliedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_assistance_results", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_objective_assistance_results_roadmap_objectives_Organizatio~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "objective_claim_drafts",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ProgressKeys = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_claim_drafts", x => new { x.OrganizationId, x.ObjectiveId });
                    table.ForeignKey(
                        name: "FK_objective_claim_drafts_roadmap_objectives_OrganizationId_Ob~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "objective_review_records",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_review_records", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_objective_review_records_roadmap_objectives_OrganizationId_~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "objective_reviews",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    AssignmentVersion = table.Column<long>(type: "bigint", nullable: false),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApproverPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApproverName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AgreementRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    AgreedRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    CurrentSubmissionId = table.Column<Guid>(type: "uuid", nullable: true),
                    HasAgreedWork = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_objective_reviews", x => new { x.OrganizationId, x.ObjectiveId });
                    table.ForeignKey(
                        name: "FK_objective_reviews_roadmap_objectives_OrganizationId_Objecti~",
                        columns: x => new { x.OrganizationId, x.ObjectiveId },
                        principalSchema: "growth",
                        principalTable: "roadmap_objectives",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "skill_levels",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    IncludesLowerLevels = table.Column<bool>(type: "boolean", nullable: false),
                    LowerLevelExceptions = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_levels", x => new { x.OrganizationId, x.SkillId, x.Revision, x.Key });
                    table.ForeignKey(
                        name: "FK_skill_levels_skill_revisions_OrganizationId_SkillId_Revision",
                        columns: x => new { x.OrganizationId, x.SkillId, x.Revision },
                        principalSchema: "growth",
                        principalTable: "skill_revisions",
                        principalColumns: new[] { "OrganizationId", "SkillId", "Number" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_draft_findings",
                schema: "growth",
                columns: table => new
                {
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Narrative = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    AssessedPointKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    DeferralReason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    LevelDecision = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Basis = table.Column<int>(type: "integer", nullable: false),
                    PriorSourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExperienceConfirmation = table.Column<JsonDocument>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_draft_findings", x => new { x.OrganizationId, x.ParticipantId, x.SkillSlug });
                    table.ForeignKey(
                        name: "FK_review_draft_findings_review_participants_OrganizationId_Pa~",
                        columns: x => new { x.OrganizationId, x.ParticipantId },
                        principalSchema: "growth",
                        principalTable: "review_participants",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "review_submissions",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AfterDisclosure = table.Column<bool>(type: "boolean", nullable: false),
                    Content = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    Scope = table.Column<JsonDocument>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_submissions", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_review_submissions_performance_reviews_OrganizationId_Revie~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_review_submissions_review_participants_OrganizationId_Parti~",
                        columns: x => new { x.OrganizationId, x.ParticipantId },
                        principalSchema: "growth",
                        principalTable: "review_participants",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "skill_points",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    RequiredXp = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_points", x => new { x.OrganizationId, x.SkillId, x.Revision, x.LevelKey, x.Key });
                    table.ForeignKey(
                        name: "FK_skill_points_skill_levels_OrganizationId_SkillId_Revision_L~",
                        columns: x => new { x.OrganizationId, x.SkillId, x.Revision, x.LevelKey },
                        principalSchema: "growth",
                        principalTable: "skill_levels",
                        principalColumns: new[] { "OrganizationId", "SkillId", "Revision", "Key" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "target_profile_requirements",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SkillRevision = table.Column<int>(type: "integer", nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_target_profile_requirements", x => new { x.OrganizationId, x.ProfileId, x.Revision, x.SkillId });
                    table.ForeignKey(
                        name: "FK_target_profile_requirements_skill_levels_OrganizationId_Ski~",
                        columns: x => new { x.OrganizationId, x.SkillId, x.SkillRevision, x.LevelKey },
                        principalSchema: "growth",
                        principalTable: "skill_levels",
                        principalColumns: new[] { "OrganizationId", "SkillId", "Revision", "Key" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_target_profile_requirements_target_profile_revisions_Organi~",
                        columns: x => new { x.OrganizationId, x.ProfileId, x.Revision },
                        principalSchema: "growth",
                        principalTable: "target_profile_revisions",
                        principalColumns: new[] { "OrganizationId", "ProfileId", "Number" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_agent_checkpoints_PartitionKey_ConversationKey_SessionId_Se~",
                schema: "growth",
                table: "agent_checkpoints",
                columns: new[] { "PartitionKey", "ConversationKey", "SessionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessor_capability_evidence_OrganizationId_ReviewId",
                schema: "growth",
                table: "assessor_capability_evidence",
                columns: new[] { "OrganizationId", "ReviewId" });

            migrationBuilder.CreateIndex(
                name: "IX_assessor_capability_skills_OrganizationId_SkillId",
                schema: "growth",
                table: "assessor_capability_skills",
                columns: new[] { "OrganizationId", "SkillId" });

            migrationBuilder.CreateIndex(
                name: "IX_assessor_capability_tags_OrganizationId_TagId",
                schema: "growth",
                table: "assessor_capability_tags",
                columns: new[] { "OrganizationId", "TagId" });

            migrationBuilder.CreateIndex(
                name: "IX_confirmed_experience_OrganizationId_PersonId_SkillSlug_Conf~",
                schema: "growth",
                table: "confirmed_experience",
                columns: new[] { "OrganizationId", "PersonId", "SkillSlug", "ConfirmedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_conversation_entries_PartitionKey_ConversationKey_Sequence",
                schema: "growth",
                table: "conversation_entries",
                columns: new[] { "PartitionKey", "ConversationKey", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_experience_entries_OrganizationId_PersonId_IsArchived",
                schema: "growth",
                table: "experience_entries",
                columns: new[] { "OrganizationId", "PersonId", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_experience_skills_OrganizationId_EntryId_SkillSlug",
                schema: "growth",
                table: "experience_skills",
                columns: new[] { "OrganizationId", "EntryId", "SkillSlug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_experience_skills_OrganizationId_SkillId",
                schema: "growth",
                table: "experience_skills",
                columns: new[] { "OrganizationId", "SkillId" });

            migrationBuilder.CreateIndex(
                name: "IX_historical_assessments_OrganizationId_PersonId_SourceSha256",
                schema: "growth",
                table: "historical_assessments",
                columns: new[] { "OrganizationId", "PersonId", "SourceSha256" },
                unique: true,
                filter: "\"SourceSha256\" <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_historical_assessments_OrganizationId_Slug",
                schema: "growth",
                table: "historical_assessments",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_historical_baselines_OrganizationId_AssessmentId_SourceSki~1",
                schema: "growth",
                table: "historical_baselines",
                columns: new[] { "OrganizationId", "AssessmentId", "SourceSkillKey", "AssessmentVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_historical_baselines_OrganizationId_AssessmentId_SourceSkil~",
                schema: "growth",
                table: "historical_baselines",
                columns: new[] { "OrganizationId", "AssessmentId", "SourceSkillKey" },
                unique: true,
                filter: "\"ConfirmedAt\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_historical_baselines_OrganizationId_PersonId_ConfirmedAt",
                schema: "growth",
                table: "historical_baselines",
                columns: new[] { "OrganizationId", "PersonId", "ConfirmedAt" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_subject_timeline",
                schema: "growth",
                table: "history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_objective_assistance_conversations_OrganizationId_Objective~",
                schema: "growth",
                table: "objective_assistance_conversations",
                columns: new[] { "OrganizationId", "ObjectiveId", "OwnerId", "OwnerPersonId", "Kind", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_objective_assistance_results_OrganizationId_ObjectiveId_App~",
                schema: "growth",
                table: "objective_assistance_results",
                columns: new[] { "OrganizationId", "ObjectiveId", "AppliedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_objective_review_records_OrganizationId_ObjectiveId_Recorde~",
                schema: "growth",
                table: "objective_review_records",
                columns: new[] { "OrganizationId", "ObjectiveId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_objective_reviews_OrganizationId_ApproverUserId_ApproverPer~",
                schema: "growth",
                table: "objective_reviews",
                columns: new[] { "OrganizationId", "ApproverUserId", "ApproverPersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_review_requests_OrganizationId_PersonId_Request~",
                schema: "growth",
                table: "performance_review_requests",
                columns: new[] { "OrganizationId", "PersonId", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_review_requests_OrganizationId_ReviewId",
                schema: "growth",
                table: "performance_review_requests",
                columns: new[] { "OrganizationId", "ReviewId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_performance_reviews_OrganizationId_PersonId_State",
                schema: "growth",
                table: "performance_reviews",
                columns: new[] { "OrganizationId", "PersonId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_planning_draft_conversations_OrganizationId_OwnerId_Roadmap~",
                schema: "growth",
                table: "planning_draft_conversations",
                columns: new[] { "OrganizationId", "OwnerId", "RoadmapId", "SkillSlug", "ProfileSlug", "Kind", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_review_coverage_reports_OrganizationId_ReviewId",
                schema: "growth",
                table: "review_coverage_reports",
                columns: new[] { "OrganizationId", "ReviewId" });

            migrationBuilder.CreateIndex(
                name: "IX_review_draft_conversations_OrganizationId_ReviewId_OwnerId_~",
                schema: "growth",
                table: "review_draft_conversations",
                columns: new[] { "OrganizationId", "ReviewId", "OwnerId", "Kind", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_review_events_OrganizationId_ReviewId",
                schema: "growth",
                table: "review_events",
                columns: new[] { "OrganizationId", "ReviewId" });

            migrationBuilder.CreateIndex(
                name: "IX_review_level_outcomes_OrganizationId_PersonId_ConfirmedAt",
                schema: "growth",
                table: "review_level_outcomes",
                columns: new[] { "OrganizationId", "PersonId", "ConfirmedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_review_meeting_plans_OrganizationId_PlannerUserId_PlannedOn",
                schema: "growth",
                table: "review_meeting_plans",
                columns: new[] { "OrganizationId", "PlannerUserId", "PlannedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_review_participants_OrganizationId_ReviewId_StageKey",
                schema: "growth",
                table: "review_participants",
                columns: new[] { "OrganizationId", "ReviewId", "StageKey" });

            migrationBuilder.CreateIndex(
                name: "IX_review_participants_OrganizationId_ReviewId_UserId",
                schema: "growth",
                table: "review_participants",
                columns: new[] { "OrganizationId", "ReviewId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_review_sources_OrganizationId_ReviewId_OriginKey",
                schema: "growth",
                table: "review_sources",
                columns: new[] { "OrganizationId", "ReviewId", "OriginKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_review_stages_OrganizationId_ReviewId_Position",
                schema: "growth",
                table: "review_stages",
                columns: new[] { "OrganizationId", "ReviewId", "Position" });

            migrationBuilder.CreateIndex(
                name: "IX_review_submissions_OrganizationId_ParticipantId",
                schema: "growth",
                table: "review_submissions",
                columns: new[] { "OrganizationId", "ParticipantId" });

            migrationBuilder.CreateIndex(
                name: "IX_review_submissions_OrganizationId_ReviewId",
                schema: "growth",
                table: "review_submissions",
                columns: new[] { "OrganizationId", "ReviewId" });

            migrationBuilder.CreateIndex(
                name: "IX_roadmap_assessors_OrganizationId_UserId_PersonId",
                schema: "growth",
                table: "roadmap_assessors",
                columns: new[] { "OrganizationId", "UserId", "PersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_roadmap_objectives_OrganizationId_RoadmapId",
                schema: "growth",
                table: "roadmap_objectives",
                columns: new[] { "OrganizationId", "RoadmapId" });

            migrationBuilder.CreateIndex(
                name: "IX_roadmap_objectives_OrganizationId_Slug",
                schema: "growth",
                table: "roadmap_objectives",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_roadmap_participants_OrganizationId_UserId_ParticipantPerso~",
                schema: "growth",
                table: "roadmap_participants",
                columns: new[] { "OrganizationId", "UserId", "ParticipantPersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_roadmaps_OrganizationId_PersonId",
                schema: "growth",
                table: "roadmaps",
                columns: new[] { "OrganizationId", "PersonId" },
                unique: true,
                filter: "\"State\" = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_roadmaps_OrganizationId_PersonId_Id",
                schema: "growth",
                table: "roadmaps",
                columns: new[] { "OrganizationId", "PersonId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_skill_tags_OrganizationId_TagId",
                schema: "growth",
                table: "skill_tags",
                columns: new[] { "OrganizationId", "TagId" });

            migrationBuilder.CreateIndex(
                name: "IX_skills_OrganizationId_Slug",
                schema: "growth",
                table: "skills",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tags_OrganizationId_NormalizedGroup_NormalizedName",
                schema: "growth",
                table: "tags",
                columns: new[] { "OrganizationId", "NormalizedGroup", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_target_profile_requirements_OrganizationId_SkillId_SkillRev~",
                schema: "growth",
                table: "target_profile_requirements",
                columns: new[] { "OrganizationId", "SkillId", "SkillRevision", "LevelKey" });

            migrationBuilder.CreateIndex(
                name: "IX_target_profiles_OrganizationId_Slug",
                schema: "growth",
                table: "target_profiles",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_checkpoints",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "agent_history",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessment_conclusions",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessment_experience_claims",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessment_participants",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessment_reported_summaries",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessment_skill_contributions",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessor_capability_evidence",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessor_capability_skills",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessor_capability_tags",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "confirmed_experience",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "conversation_entries",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "experience_evidence",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "experience_policies",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "experience_skills",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "first_review_targets",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "historical_baselines",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "history",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_assistance_conversations",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_assistance_results",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_claim_drafts",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_review_records",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "objective_reviews",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "performance_review_requests",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "planning_draft_conversations",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_cadence_choices",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_consolidated_findings",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_coverage_reports",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_draft_conversations",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_draft_findings",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_events",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_level_outcomes",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_meeting_plans",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_notification_receipts",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_recurrence_settings",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_scope",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_sources",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_submissions",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmap_assessors",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmap_participants",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "skill_points",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "skill_tags",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "target_profile_requirements",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessment_skills",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessor_capability_profiles",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "experience_entries",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmap_objectives",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_participants",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmap_assessor_sets",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmap_participant_sets",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "tags",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "skill_levels",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "target_profile_revisions",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "historical_assessments",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_stages",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmaps",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "skill_revisions",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "target_profiles",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "performance_reviews",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "skills",
                schema: "growth");
        }
    }
}
