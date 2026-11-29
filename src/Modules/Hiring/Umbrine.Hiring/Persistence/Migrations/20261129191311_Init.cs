using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "hiring");

            migrationBuilder.CreateTable(
                name: "agent_checkpoints",
                schema: "hiring",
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
                schema: "hiring",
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
                name: "candidates",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    ExternalReference = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ExternalSystem = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CvText = table.Column<string>(type: "character varying(250000)", maxLength: 250000, nullable: false),
                    BackgroundNotes = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidates", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "conversation_entries",
                schema: "hiring",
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
                name: "criteria",
                schema: "hiring",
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
                    table.PrimaryKey("PK_criteria", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "criterion_defaults",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criterion_defaults", x => x.OrganizationId);
                });

            migrationBuilder.CreateTable(
                name: "history",
                schema: "hiring",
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
                name: "interview_content",
                schema: "hiring",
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
                    table.PrimaryKey("PK_interview_content", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "interview_content_batches",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Count = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    TechnologyContext = table.Column<string>(type: "text", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    WorkflowVersion = table.Column<string>(type: "text", nullable: false),
                    Model = table.Column<string>(type: "text", nullable: false),
                    Deployment = table.Column<string>(type: "text", nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    InputSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedSlugs = table.Column<List<string>>(type: "text[]", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_content_batches", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "interview_content_exclusions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Concepts = table.Column<string>(type: "text", nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "integer", nullable: true),
                    FollowUps = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PositiveSignals = table.Column<string>(type: "text", nullable: false),
                    Prompt = table.Column<string>(type: "text", nullable: false),
                    RedFlags = table.Column<string>(type: "text", nullable: false),
                    TechnologyContext = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_content_exclusions", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "interviewers",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonSlug = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    IsAcceptingInterviews = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Technologies = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interviewers", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "opening_types",
                schema: "hiring",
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
                    table.PrimaryKey("PK_opening_types", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "openings",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CodeSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "C"),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    BackgroundNotes = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    OpeningTypeRevision = table.Column<int>(type: "integer", nullable: true),
                    OpeningTypeSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_openings", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "organization_interview_methods",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Instructions = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_interview_methods", x => x.OrganizationId);
                });

            migrationBuilder.CreateTable(
                name: "personal_interview_methods",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Instructions = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personal_interview_methods", x => new { x.OrganizationId, x.OwnerId });
                });

            migrationBuilder.CreateTable(
                name: "workflow_revisions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsOpeningPlan = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_workflow_revisions", x => new { x.OrganizationId, x.TemplateId, x.Revision });
                });

            migrationBuilder.CreateTable(
                name: "criterion_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    Scope = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criterion_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_criterion_conversations_criteria_OrganizationId_CriterionId",
                        columns: x => new { x.OrganizationId, x.CriterionId },
                        principalSchema: "hiring",
                        principalTable: "criteria",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "criterion_revisions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Context = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criterion_revisions", x => new { x.OrganizationId, x.CriterionId, x.Number });
                    table.ForeignKey(
                        name: "FK_criterion_revisions_criteria_OrganizationId_CriterionId",
                        columns: x => new { x.OrganizationId, x.CriterionId },
                        principalSchema: "hiring",
                        principalTable: "criteria",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "criterion_default_levels",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criterion_default_levels", x => new { x.OrganizationId, x.Key });
                    table.ForeignKey(
                        name: "FK_criterion_default_levels_criterion_defaults_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "hiring",
                        principalTable: "criterion_defaults",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_content_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    InputSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_content_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_content_conversations_interview_content_Organizat~",
                        columns: x => new { x.OrganizationId, x.ItemId },
                        principalSchema: "hiring",
                        principalTable: "interview_content",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_content_revisions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    Context = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Concepts = table.Column<string>(type: "text", nullable: false),
                    EstimatedMinutes = table.Column<int>(type: "integer", nullable: true),
                    FollowUps = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    PositiveSignals = table.Column<string>(type: "text", nullable: false),
                    Prompt = table.Column<string>(type: "text", nullable: false),
                    RedFlags = table.Column<string>(type: "text", nullable: false),
                    TechnologyContext = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_content_revisions", x => new { x.OrganizationId, x.ItemId, x.Number });
                    table.ForeignKey(
                        name: "FK_interview_content_revisions_interview_content_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.ItemId },
                        principalSchema: "hiring",
                        principalTable: "interview_content",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_content_exclusion_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExclusionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CriterionRevision = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_content_exclusion_criteria", x => new { x.OrganizationId, x.ExclusionId, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_interview_content_exclusion_criteria_interview_content_excl~",
                        columns: x => new { x.OrganizationId, x.ExclusionId },
                        principalSchema: "hiring",
                        principalTable: "interview_content_exclusions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interviewer_qualifications",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    MaximumLevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RubricFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TechnologyContext = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interviewer_qualifications", x => new { x.OrganizationId, x.PersonId, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_interviewer_qualifications_interviewers_OrganizationId_Pers~",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "hiring",
                        principalTable: "interviewers",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "opening_type_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CatalogueJson = table.Column<string>(type: "jsonb", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true),
                    RatingScaleJson = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_type_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_opening_type_conversations_opening_types_OrganizationId_Ope~",
                        columns: x => new { x.OrganizationId, x.OpeningTypeId },
                        principalSchema: "hiring",
                        principalTable: "opening_types",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_type_revisions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    BackgroundNotes = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_type_revisions", x => new { x.OrganizationId, x.OpeningTypeId, x.Number });
                    table.ForeignKey(
                        name: "FK_opening_type_revisions_opening_types_OrganizationId_Opening~",
                        columns: x => new { x.OrganizationId, x.OpeningTypeId },
                        principalSchema: "hiring",
                        principalTable: "opening_types",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "considerations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CandidateId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    CvText = table.Column<string>(type: "character varying(250000)", maxLength: 250000, nullable: false),
                    UsesCandidateBackgroundNotes = table.Column<bool>(type: "boolean", nullable: false),
                    BackgroundNotes = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    ScreeningNotes = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    BriefSummary = table.Column<string>(type: "character varying(32000)", maxLength: 32000, nullable: false),
                    BriefSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ScreeningDecision_BasisVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ScreeningDecision_BriefSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ScreeningDecision_ConsiderationVersion = table.Column<long>(type: "bigint", nullable: true),
                    ScreeningDecision_DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ScreeningDecision_DecidedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ScreeningDecision_Outcome = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ScreeningDecision_Reason = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    ScreeningDecision_WasBriefStale = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_considerations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_considerations_candidates_OrganizationId_CandidateId",
                        columns: x => new { x.OrganizationId, x.CandidateId },
                        principalSchema: "hiring",
                        principalTable: "candidates",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_considerations_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_additional_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_additional_criteria", x => new { x.OrganizationId, x.OpeningId, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_opening_additional_criteria_openings_OrganizationId_Opening~",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "opening_addresses",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_addresses", x => new { x.OrganizationId, x.Slug });
                    table.ForeignKey(
                        name: "FK_opening_addresses_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_blueprint_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    InputSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_blueprint_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_opening_blueprint_conversations_openings_OrganizationId_Ope~",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_blueprints",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    TotalMinutes = table.Column<int>(type: "integer", nullable: true),
                    Context = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_blueprints", x => new { x.OrganizationId, x.OpeningId });
                    table.ForeignKey(
                        name: "FK_opening_blueprints_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    SourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CatalogueJson = table.Column<string>(type: "jsonb", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true),
                    RatingScaleJson = table.Column<string>(type: "jsonb", nullable: false),
                    TypeCatalogueJson = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_opening_conversations_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_interviewer_pools",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    PersonIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_interviewer_pools", x => new { x.OrganizationId, x.OpeningId });
                    table.ForeignKey(
                        name: "FK_opening_interviewer_pools_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_preparations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CoordinatorPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewerPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    CoordinatorAssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewerAssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedByPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ReviewComment = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_preparations", x => new { x.OrganizationId, x.OpeningId });
                    table.ForeignKey(
                        name: "FK_opening_preparations_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "opening_requirements",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetLevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Priority = table.Column<string>(type: "text", nullable: true),
                    AssessmentNotes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    IsExcluded = table.Column<bool>(type: "boolean", nullable: false),
                    RevisionOverride = table.Column<int>(type: "integer", nullable: true),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_requirements", x => new { x.OrganizationId, x.OpeningId, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_opening_requirements_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "opening_workflow_selections",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanTemplateId = table.Column<Guid>(type: "uuid", nullable: true),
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
                        columns: x => new { x.OrganizationId, x.PlanTemplateId, x.Revision },
                        principalSchema: "hiring",
                        principalTable: "workflow_revisions",
                        principalColumns: new[] { "OrganizationId", "TemplateId", "Revision" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_opening_workflow_selections_workflow_revisions_Organizatio~1",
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
                name: "criterion_rubric_levels",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criterion_rubric_levels", x => new { x.OrganizationId, x.CriterionId, x.Revision, x.Key });
                    table.ForeignKey(
                        name: "FK_criterion_rubric_levels_criterion_revisions_OrganizationId_~",
                        columns: x => new { x.OrganizationId, x.CriterionId, x.Revision },
                        principalSchema: "hiring",
                        principalTable: "criterion_revisions",
                        principalColumns: new[] { "OrganizationId", "CriterionId", "Number" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_content_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentRevision = table.Column<int>(type: "integer", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CriterionRevision = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_content_criteria", x => new { x.OrganizationId, x.ItemId, x.ContentRevision, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_interview_content_criteria_interview_content_revisions_Orga~",
                        columns: x => new { x.OrganizationId, x.ItemId, x.ContentRevision },
                        principalSchema: "hiring",
                        principalTable: "interview_content_revisions",
                        principalColumns: new[] { "OrganizationId", "ItemId", "Number" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_content_exclusion_guidance",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExclusionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Signals = table.Column<string>(type: "text", nullable: false),
                    FollowUps = table.Column<string>(type: "text", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_content_exclusion_guidance", x => new { x.OrganizationId, x.ExclusionId, x.CriterionSlug, x.LevelKey });
                    table.ForeignKey(
                        name: "FK_interview_content_exclusion_guidance_interview_content_excl~",
                        columns: x => new { x.OrganizationId, x.ExclusionId, x.CriterionSlug },
                        principalSchema: "hiring",
                        principalTable: "interview_content_exclusion_criteria",
                        principalColumns: new[] { "OrganizationId", "ExclusionId", "CriterionSlug" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "opening_type_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningTypeRevision = table.Column<int>(type: "integer", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    CriterionRevision = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_type_criteria", x => new { x.OrganizationId, x.OpeningTypeId, x.OpeningTypeRevision, x.CriterionId });
                    table.ForeignKey(
                        name: "FK_opening_type_criteria_criterion_revisions_OrganizationId_Cr~",
                        columns: x => new { x.OrganizationId, x.CriterionId, x.CriterionRevision },
                        principalSchema: "hiring",
                        principalTable: "criterion_revisions",
                        principalColumns: new[] { "OrganizationId", "CriterionId", "Number" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_opening_type_criteria_opening_type_revisions_OrganizationId~",
                        columns: x => new { x.OrganizationId, x.OpeningTypeId, x.OpeningTypeRevision },
                        principalSchema: "hiring",
                        principalTable: "opening_type_revisions",
                        principalColumns: new[] { "OrganizationId", "OpeningTypeId", "Number" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "candidate_brief_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    InputSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_brief_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_candidate_brief_conversations_considerations_OrganizationId~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "candidate_brief_findings",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Evidence = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ToVerify = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    SourceKeys = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_brief_findings", x => new { x.OrganizationId, x.ConsiderationId, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_candidate_brief_findings_considerations_OrganizationId_Cons~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_preparation_conversations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityKey = table.Column<int>(type: "integer", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    InputVersion = table.Column<long>(type: "bigint", nullable: false),
                    ParticipantIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    WorkflowVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Deployment = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CheckpointId = table.Column<string>(type: "text", nullable: true),
                    SessionId = table.Column<string>(type: "text", nullable: true),
                    RequestId = table.Column<string>(type: "text", nullable: true),
                    InputSourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProposalJson = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_preparation_conversations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_preparation_conversations_considerations_Organiza~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_preparations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityKey = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TotalMinutes = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_preparations", x => new { x.OrganizationId, x.ConsiderationId, x.ActivityKey });
                    table.ForeignKey(
                        name: "FK_interview_preparations_considerations_OrganizationId_Consid~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_sessions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityKey = table.Column<int>(type: "integer", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CandidateName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OpeningName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OpeningDescription = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TotalMinutes = table.Column<int>(type: "integer", nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PreparationVersion = table.Column<long>(type: "bigint", nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SharedContext = table.Column<string>(type: "character varying(128000)", maxLength: 128000, nullable: false),
                    ClockStatus = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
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
                name: "opening_blueprint_sections",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Objective = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Responsibility = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Minutes = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_blueprint_sections", x => new { x.OrganizationId, x.OpeningId, x.Key });
                    table.ForeignKey(
                        name: "FK_opening_blueprint_sections_opening_blueprints_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "opening_blueprints",
                        principalColumns: new[] { "OrganizationId", "OpeningId" },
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
                    TotalMinutes = table.Column<int>(type: "integer", nullable: true),
                    RequiresLibraryQuestion = table.Column<bool>(type: "boolean", nullable: false),
                    RequiredAssessorCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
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
                name: "interview_content_level_guidance",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentRevision = table.Column<int>(type: "integer", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Signals = table.Column<string>(type: "text", nullable: false),
                    FollowUps = table.Column<string>(type: "text", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_content_level_guidance", x => new { x.OrganizationId, x.ItemId, x.ContentRevision, x.CriterionSlug, x.LevelKey });
                    table.ForeignKey(
                        name: "FK_interview_content_level_guidance_interview_content_criteria~",
                        columns: x => new { x.OrganizationId, x.ItemId, x.ContentRevision, x.CriterionSlug },
                        principalSchema: "hiring",
                        principalTable: "interview_content_criteria",
                        principalColumns: new[] { "OrganizationId", "ItemId", "ContentRevision", "CriterionSlug" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "candidate_brief_warnings",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Message = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    SourceKeys = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_candidate_brief_warnings", x => new { x.OrganizationId, x.ConsiderationId, x.CriterionSlug, x.Position });
                    table.ForeignKey(
                        name: "FK_candidate_brief_warnings_candidate_brief_findings_Organizat~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId, x.CriterionSlug },
                        principalSchema: "hiring",
                        principalTable: "candidate_brief_findings",
                        principalColumns: new[] { "OrganizationId", "ConsiderationId", "CriterionSlug" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_preparation_sections",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityKey = table.Column<int>(type: "integer", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Objective = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Responsibility = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DeliveryNotes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Minutes = table.Column<int>(type: "integer", nullable: true),
                    CriterionSlugs = table.Column<string[]>(type: "text[]", nullable: false),
                    ParticipantIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_preparation_sections", x => new { x.OrganizationId, x.ConsiderationId, x.ActivityKey, x.Key });
                    table.ForeignKey(
                        name: "FK_interview_preparation_sections_interview_preparations_Organ~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId, x.ActivityKey },
                        principalSchema: "hiring",
                        principalTable: "interview_preparations",
                        principalColumns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey" },
                        onDelete: ReferentialAction.Cascade);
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
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Draft"),
                    Revision = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    Summary = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    ImpressionComment = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    OverallRating = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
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
                    SharedUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    SharedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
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
                name: "interview_time_slices",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    MaterialSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_time_slices", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_interview_time_slices_interview_sessions_OrganizationId_Ses~",
                        columns: x => new { x.OrganizationId, x.SessionId },
                        principalSchema: "hiring",
                        principalTable: "interview_sessions",
                        principalColumns: new[] { "OrganizationId", "Id" },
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
                    HandoffNotes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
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
                name: "opening_blueprint_section_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_blueprint_section_criteria", x => new { x.OrganizationId, x.OpeningId, x.SectionKey, x.CriterionSlug });
                    table.ForeignKey(
                        name: "FK_opening_blueprint_section_criteria_opening_blueprint_sectio~",
                        columns: x => new { x.OrganizationId, x.OpeningId, x.SectionKey },
                        principalSchema: "hiring",
                        principalTable: "opening_blueprint_sections",
                        principalColumns: new[] { "OrganizationId", "OpeningId", "Key" },
                        onDelete: ReferentialAction.Cascade);
                });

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

            migrationBuilder.CreateTable(
                name: "interview_preparation_materials",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityKey = table.Column<int>(type: "integer", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsBackup = table.Column<bool>(type: "boolean", nullable: false),
                    Rationale = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    DiscussionGuide = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    PlannedMinutes = table.Column<int>(type: "integer", nullable: true),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_preparation_materials", x => new { x.OrganizationId, x.ConsiderationId, x.ActivityKey, x.SectionKey, x.Slug });
                    table.ForeignKey(
                        name: "FK_interview_preparation_materials_interview_preparation_secti~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId, x.ActivityKey, x.SectionKey },
                        principalSchema: "hiring",
                        principalTable: "interview_preparation_sections",
                        principalColumns: new[] { "OrganizationId", "ConsiderationId", "ActivityKey", "Key" },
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
                    RequirementGap = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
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
                    DiscussionGuide = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    PlannedMinutes = table.Column<int>(type: "integer", nullable: true),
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
                name: "IX_agent_checkpoints_PartitionKey_ConversationKey_SessionId_Se~",
                schema: "hiring",
                table: "agent_checkpoints",
                columns: new[] { "PartitionKey", "ConversationKey", "SessionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_candidate_brief_conversations_OrganizationId_ConsiderationI~",
                schema: "hiring",
                table: "candidate_brief_conversations",
                columns: new[] { "OrganizationId", "ConsiderationId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_candidates_OrganizationId_Slug",
                schema: "hiring",
                table: "candidates",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_considerations_OrganizationId_CandidateId_OpeningId",
                schema: "hiring",
                table: "considerations",
                columns: new[] { "OrganizationId", "CandidateId", "OpeningId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_considerations_OrganizationId_OpeningId",
                schema: "hiring",
                table: "considerations",
                columns: new[] { "OrganizationId", "OpeningId" });

            migrationBuilder.CreateIndex(
                name: "IX_considerations_OrganizationId_Slug",
                schema: "hiring",
                table: "considerations",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_conversation_entries_PartitionKey_ConversationKey_Sequence",
                schema: "hiring",
                table: "conversation_entries",
                columns: new[] { "PartitionKey", "ConversationKey", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_criteria_OrganizationId_Slug",
                schema: "hiring",
                table: "criteria",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_criterion_conversations_OrganizationId_CriterionId_OwnerId_~",
                schema: "hiring",
                table: "criterion_conversations",
                columns: new[] { "OrganizationId", "CriterionId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_subject_timeline",
                schema: "hiring",
                table: "history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_content_OrganizationId_Slug",
                schema: "hiring",
                table: "interview_content",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_interview_content_batches_OrganizationId_OwnerId_CriterionS~",
                schema: "hiring",
                table: "interview_content_batches",
                columns: new[] { "OrganizationId", "OwnerId", "CriterionSlug", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_content_conversations_OrganizationId_ItemId_Owner~",
                schema: "hiring",
                table: "interview_content_conversations",
                columns: new[] { "OrganizationId", "ItemId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_content_exclusions_OrganizationId_OwnerId_Created~",
                schema: "hiring",
                table: "interview_content_exclusions",
                columns: new[] { "OrganizationId", "OwnerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_content_exclusions_OrganizationId_OwnerId_ItemId",
                schema: "hiring",
                table: "interview_content_exclusions",
                columns: new[] { "OrganizationId", "OwnerId", "ItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_notes_OrganizationId_SessionId_OwnerId",
                schema: "hiring",
                table: "interview_notes",
                columns: new[] { "OrganizationId", "SessionId", "OwnerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_interview_preparation_conversations_OrganizationId_Consider~",
                schema: "hiring",
                table: "interview_preparation_conversations",
                columns: new[] { "OrganizationId", "ConsiderationId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_interview_report_completions_OrganizationId_ReportId_Revisi~",
                schema: "hiring",
                table: "interview_report_completions",
                columns: new[] { "OrganizationId", "ReportId", "Revision" },
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_interview_time_slices_OrganizationId_SessionId",
                schema: "hiring",
                table: "interview_time_slices",
                columns: new[] { "OrganizationId", "SessionId" });

            migrationBuilder.CreateIndex(
                name: "IX_interviewers_OrganizationId_PersonSlug",
                schema: "hiring",
                table: "interviewers",
                columns: new[] { "OrganizationId", "PersonSlug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_opening_addresses_OrganizationId_OpeningId",
                schema: "hiring",
                table: "opening_addresses",
                columns: new[] { "OrganizationId", "OpeningId" });

            migrationBuilder.CreateIndex(
                name: "IX_opening_blueprint_conversations_OrganizationId_OpeningId_Ow~",
                schema: "hiring",
                table: "opening_blueprint_conversations",
                columns: new[] { "OrganizationId", "OpeningId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_opening_conversations_OrganizationId_OpeningId_OwnerId_Upda~",
                schema: "hiring",
                table: "opening_conversations",
                columns: new[] { "OrganizationId", "OpeningId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_opening_type_conversations_OrganizationId_OpeningTypeId_Own~",
                schema: "hiring",
                table: "opening_type_conversations",
                columns: new[] { "OrganizationId", "OpeningTypeId", "OwnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_opening_type_criteria_OrganizationId_CriterionId_CriterionR~",
                schema: "hiring",
                table: "opening_type_criteria",
                columns: new[] { "OrganizationId", "CriterionId", "CriterionRevision" });

            migrationBuilder.CreateIndex(
                name: "IX_opening_types_OrganizationId_Slug",
                schema: "hiring",
                table: "opening_types",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_opening_workflow_selections_OrganizationId_PlanTemplateId_R~",
                schema: "hiring",
                table: "opening_workflow_selections",
                columns: new[] { "OrganizationId", "PlanTemplateId", "Revision" });

            migrationBuilder.CreateIndex(
                name: "IX_opening_workflow_selections_OrganizationId_TemplateId_Revis~",
                schema: "hiring",
                table: "opening_workflow_selections",
                columns: new[] { "OrganizationId", "TemplateId", "Revision" });

            migrationBuilder.CreateIndex(
                name: "IX_openings_OrganizationId_Slug",
                schema: "hiring",
                table: "openings",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agent_checkpoints",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "agent_history",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "candidate_brief_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "candidate_brief_warnings",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "conversation_entries",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "criterion_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "criterion_default_levels",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "criterion_rubric_levels",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "history",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content_batches",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content_exclusion_guidance",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content_level_guidance",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_evidence",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_preparation_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_preparation_materials",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_report_completion_findings",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_report_completion_sources",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_report_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_report_findings",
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
                name: "interview_time_slices",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interviewer_qualifications",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_additional_criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_addresses",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_blueprint_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_blueprint_section_criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_interviewer_pools",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_preparations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_requirements",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_type_conversations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_type_criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_workflow_selections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "organization_interview_methods",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "personal_interview_methods",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "pipeline_assessments",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "pipeline_decisions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_interview_questions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_interview_sections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "candidate_brief_findings",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "criterion_defaults",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content_exclusion_criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content_criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_notes",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_preparation_sections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_report_completions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_session_sections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_session_criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interviewers",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_blueprint_sections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "criterion_revisions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_type_revisions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "pipeline_cases",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_interview_activities",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content_exclusions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content_revisions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_preparations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_reports",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_blueprints",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_types",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_stages",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_content",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_sessions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "workflow_revisions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "considerations",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "candidates",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "openings",
                schema: "hiring");
        }
    }
}
