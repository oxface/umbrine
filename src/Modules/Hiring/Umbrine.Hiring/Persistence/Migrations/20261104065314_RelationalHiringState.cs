using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    // Reconstructed from the recorded intermediate schema; retain this ID once applied.
    public partial class InitialRelationalHiringState : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BackgroundNotes",
                schema: "hiring",
                table: "openings",
                type: "character varying(16000)",
                maxLength: 16000,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "hiring",
                table: "openings",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<int>(
                name: "OpeningTypeRevision",
                schema: "hiring",
                table: "openings",
                type: "integer",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "OpeningTypeSlug",
                schema: "hiring",
                table: "openings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "hiring",
                table: "opening_blueprints",
                type: "character varying(16000)",
                maxLength: 16000,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "hiring",
                table: "opening_blueprints",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<int>(
                name: "TotalMinutes",
                schema: "hiring",
                table: "opening_blueprints",
                type: "integer",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Text_Concepts",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<int>(
                name: "Text_EstimatedMinutes",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "integer",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Text_FollowUps",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Text_PositiveSignals",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Text_Prompt",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Text_RedFlags",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Text_TechnologyContext",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "hiring",
                table: "criterion_revisions",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.CreateTable(
                name: "criterion_default_levels",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Label = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Position = table.Column<int>(type: "integer", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_criterion_default_levels",
                        x => new { x.OrganizationId, x.Key }
                    );
                    table.ForeignKey(
                        name: "FK_criterion_default_levels_criterion_defaults_OrganizationId",
                        column: x => x.OrganizationId,
                        principalSchema: "hiring",
                        principalTable: "criterion_defaults",
                        principalColumn: "OrganizationId",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "criterion_rubric_levels",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Key = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Label = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Description = table.Column<string>(
                        type: "character varying(16000)",
                        maxLength: 16000,
                        nullable: false
                    ),
                    Position = table.Column<int>(type: "integer", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_criterion_rubric_levels",
                        x => new
                        {
                            x.OrganizationId,
                            x.CriterionId,
                            x.Revision,
                            x.Key,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_criterion_rubric_levels_criterion_revisions_OrganizationId_~",
                        columns: x => new
                        {
                            x.OrganizationId,
                            x.CriterionId,
                            x.Revision,
                        },
                        principalSchema: "hiring",
                        principalTable: "criterion_revisions",
                        principalColumns: new[] { "OrganizationId", "CriterionId", "Number" },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "interview_content_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentRevision = table.Column<int>(type: "integer", nullable: false),
                    CriterionSlug = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    CriterionRevision = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_interview_content_criteria",
                        x => new
                        {
                            x.OrganizationId,
                            x.ItemId,
                            x.ContentRevision,
                            x.CriterionSlug,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_interview_content_criteria_interview_content_revisions_Orga~",
                        columns: x => new
                        {
                            x.OrganizationId,
                            x.ItemId,
                            x.ContentRevision,
                        },
                        principalSchema: "hiring",
                        principalTable: "interview_content_revisions",
                        principalColumns: new[] { "OrganizationId", "ItemId", "Number" },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "interviewer_qualifications",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    MaximumLevelKey = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    RubricFingerprint = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                    TechnologyContext = table.Column<string>(
                        type: "character varying(8000)",
                        maxLength: 8000,
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_interviewer_qualifications",
                        x => new
                        {
                            x.OrganizationId,
                            x.PersonId,
                            x.CriterionSlug,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_interviewer_qualifications_interviewers_OrganizationId_Pers~",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "hiring",
                        principalTable: "interviewers",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "opening_additional_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_opening_additional_criteria",
                        x => new
                        {
                            x.OrganizationId,
                            x.OpeningId,
                            x.CriterionSlug,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_opening_additional_criteria_openings_OrganizationId_Opening~",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "opening_blueprint_sections",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    Objective = table.Column<string>(
                        type: "character varying(8000)",
                        maxLength: 8000,
                        nullable: false
                    ),
                    Responsibility = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    Minutes = table.Column<int>(type: "integer", nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_opening_blueprint_sections",
                        x => new
                        {
                            x.OrganizationId,
                            x.OpeningId,
                            x.Key,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_opening_blueprint_sections_opening_blueprints_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "opening_blueprints",
                        principalColumns: new[] { "OrganizationId", "OpeningId" },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "opening_requirements",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    TargetLevelKey = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    Priority = table.Column<string>(type: "text", nullable: true),
                    AssessmentNotes = table.Column<string>(
                        type: "character varying(8000)",
                        maxLength: 8000,
                        nullable: false
                    ),
                    IsExcluded = table.Column<bool>(type: "boolean", nullable: false),
                    RevisionOverride = table.Column<int>(type: "integer", nullable: true),
                    Position = table.Column<int>(type: "integer", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_opening_requirements",
                        x => new
                        {
                            x.OrganizationId,
                            x.OpeningId,
                            x.CriterionSlug,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_opening_requirements_openings_OrganizationId_OpeningId",
                        columns: x => new { x.OrganizationId, x.OpeningId },
                        principalSchema: "hiring",
                        principalTable: "openings",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "interview_content_level_guidance",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentRevision = table.Column<int>(type: "integer", nullable: false),
                    CriterionSlug = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    LevelKey = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Signals = table.Column<string>(type: "text", nullable: false),
                    FollowUps = table.Column<string>(type: "text", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_interview_content_level_guidance",
                        x => new
                        {
                            x.OrganizationId,
                            x.ItemId,
                            x.ContentRevision,
                            x.CriterionSlug,
                            x.LevelKey,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_interview_content_level_guidance_interview_content_criteria~",
                        columns: x => new
                        {
                            x.OrganizationId,
                            x.ItemId,
                            x.ContentRevision,
                            x.CriterionSlug,
                        },
                        principalSchema: "hiring",
                        principalTable: "interview_content_criteria",
                        principalColumns: new[]
                        {
                            "OrganizationId",
                            "ItemId",
                            "ContentRevision",
                            "CriterionSlug",
                        },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "opening_blueprint_section_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    CriterionSlug = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    Position = table.Column<int>(type: "integer", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_opening_blueprint_section_criteria",
                        x => new
                        {
                            x.OrganizationId,
                            x.OpeningId,
                            x.SectionKey,
                            x.CriterionSlug,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_opening_blueprint_section_criteria_opening_blueprint_sectio~",
                        columns: x => new
                        {
                            x.OrganizationId,
                            x.OpeningId,
                            x.SectionKey,
                        },
                        principalSchema: "hiring",
                        principalTable: "opening_blueprint_sections",
                        principalColumns: new[] { "OrganizationId", "OpeningId", "Key" },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );
            // Preserve developer records in this forward schema migration; runtime code uses only the relational model.
            migrationBuilder.AddColumn<string>(
                name: "Text_Name",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.Sql(
                """
                UPDATE hiring.openings SET
                    "Description" = "DraftJson"->>'Description',
                    "BackgroundNotes" = "DraftJson"->>'BackgroundNotes',
                    "OpeningTypeSlug" = "DraftJson"->'OpeningType'->>'Slug',
                    "OpeningTypeRevision" = ("DraftJson"->'OpeningType'->>'Revision')::integer;
                INSERT INTO hiring.opening_additional_criteria ("OrganizationId", "OpeningId", "CriterionSlug", "Revision", "Position")
                SELECT o."OrganizationId", o."Id", c.value->>'CriterionSlug', (c.value->>'Revision')::integer, (c.ordinality-1)::integer
                FROM hiring.openings o CROSS JOIN LATERAL jsonb_array_elements(o."DraftJson"->'AdditionalCriteria') WITH ORDINALITY c;
                INSERT INTO hiring.opening_requirements ("OrganizationId", "OpeningId", "CriterionSlug", "TargetLevelKey", "Priority", "AssessmentNotes", "IsExcluded", "RevisionOverride", "Position")
                SELECT o."OrganizationId", o."Id", c.value->>'CriterionSlug', c.value->>'TargetLevelKey', c.value->>'Priority', c.value->>'AssessmentNotes', (c.value->>'IsExcluded')::boolean, (c.value->>'RevisionOverride')::integer, (c.ordinality-1)::integer
                FROM hiring.openings o CROSS JOIN LATERAL jsonb_array_elements(o."DraftJson"->'Requirements') WITH ORDINALITY c;
                UPDATE hiring.criterion_revisions SET "Description" = "ContentJson"->>'Description';
                INSERT INTO hiring.criterion_rubric_levels ("OrganizationId", "CriterionId", "Revision", "Key", "Label", "Description", "Position")
                SELECT r."OrganizationId", r."CriterionId", r."Number", l.value->>'Key', l.value->>'Label', l.value->>'Description', (l.ordinality-1)::integer
                FROM hiring.criterion_revisions r CROSS JOIN LATERAL jsonb_array_elements(r."ContentJson"->'Levels') WITH ORDINALITY l;
                INSERT INTO hiring.criterion_default_levels ("OrganizationId", "Key", "Label", "Position")
                SELECT d."OrganizationId", l.value->>'Key', l.value->>'Label', (l.ordinality-1)::integer
                FROM hiring.criterion_defaults d CROSS JOIN LATERAL jsonb_array_elements(d."LevelsJson") WITH ORDINALITY l;
                UPDATE hiring.interview_content_revisions SET
                    "Text_Name" = "ContentJson"->'Text'->>'Name',
                    "Kind" = "ContentJson"->>'Kind',
                    "Text_Prompt" = "ContentJson"->'Text'->>'Prompt',
                    "Text_Concepts" = "ContentJson"->'Text'->>'Concepts',
                    "Text_PositiveSignals" = "ContentJson"->'Text'->>'PositiveSignals',
                    "Text_RedFlags" = "ContentJson"->'Text'->>'RedFlags',
                    "Text_FollowUps" = "ContentJson"->'Text'->>'FollowUps',
                    "Text_EstimatedMinutes" = ("ContentJson"->'Text'->>'EstimatedMinutes')::integer,
                    "Text_TechnologyContext" = "ContentJson"->'Text'->>'TechnologyContext';
                INSERT INTO hiring.interview_content_criteria ("OrganizationId", "ItemId", "ContentRevision", "CriterionSlug", "CriterionRevision", "Position")
                SELECT r."OrganizationId", r."ItemId", r."Number", c.value->>'CriterionSlug', (c.value->>'Revision')::integer, (c.ordinality-1)::integer
                FROM hiring.interview_content_revisions r CROSS JOIN LATERAL jsonb_array_elements(r."ContentJson"->'Criteria') WITH ORDINALITY c;
                INSERT INTO hiring.interview_content_level_guidance ("OrganizationId", "ItemId", "ContentRevision", "CriterionSlug", "LevelKey", "Signals", "FollowUps", "Position")
                SELECT r."OrganizationId", r."ItemId", r."Number", c.value->>'CriterionSlug', l.value->>'LevelKey', l.value->>'Signals', l.value->>'FollowUps', (l.ordinality-1)::integer
                FROM hiring.interview_content_revisions r CROSS JOIN LATERAL jsonb_array_elements(r."ContentJson"->'Criteria') c
                CROSS JOIN LATERAL jsonb_array_elements(c.value->'LevelGuidance') WITH ORDINALITY l;
                INSERT INTO hiring.interviewer_qualifications ("OrganizationId", "PersonId", "CriterionSlug", "Revision", "MaximumLevelKey", "RubricFingerprint", "TechnologyContext")
                SELECT i."OrganizationId", i."PersonId", q.value->>'CriterionSlug', (q.value->>'Revision')::integer, q.value->>'MaximumLevelKey', q.value->>'RubricFingerprint', q.value->>'TechnologyContext'
                FROM hiring.interviewers i CROSS JOIN LATERAL jsonb_array_elements(i."Qualifications") q;
                UPDATE hiring.opening_blueprints SET "Name" = "ContentJson"->>'Name', "Description" = "ContentJson"->>'Description', "TotalMinutes" = ("ContentJson"->>'TotalMinutes')::integer;
                INSERT INTO hiring.opening_blueprint_sections ("OrganizationId", "OpeningId", "Key", "Title", "Objective", "Responsibility", "Minutes", "Position")
                SELECT b."OrganizationId", b."OpeningId", s.value->>'Key', s.value->>'Title', s.value->>'Objective', s.value->>'Responsibility', (s.value->>'Minutes')::integer, (s.ordinality-1)::integer
                FROM hiring.opening_blueprints b CROSS JOIN LATERAL jsonb_array_elements(b."ContentJson"->'Sections') WITH ORDINALITY s;
                INSERT INTO hiring.opening_blueprint_section_criteria ("OrganizationId", "OpeningId", "SectionKey", "CriterionSlug", "Position")
                SELECT b."OrganizationId", b."OpeningId", s.value->>'Key', c.value #>> '{}', (c.ordinality-1)::integer
                FROM hiring.opening_blueprints b CROSS JOIN LATERAL jsonb_array_elements(b."ContentJson"->'Sections') s
                CROSS JOIN LATERAL jsonb_array_elements(s.value->'CriterionSlugs') WITH ORDINALITY c;
                """
            );

            migrationBuilder.DropColumn(name: "DraftJson", schema: "hiring", table: "openings");

            migrationBuilder.DropColumn(
                name: "ContentJson",
                schema: "hiring",
                table: "opening_blueprints"
            );

            migrationBuilder.DropColumn(
                name: "Qualifications",
                schema: "hiring",
                table: "interviewers"
            );

            migrationBuilder.DropColumn(
                name: "ContentJson",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "ContentJson",
                schema: "hiring",
                table: "criterion_revisions"
            );

            migrationBuilder.DropColumn(
                name: "LevelsJson",
                schema: "hiring",
                table: "criterion_defaults"
            );
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DraftJson",
                schema: "hiring",
                table: "openings",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}"
            );

            migrationBuilder.AddColumn<string>(
                name: "ContentJson",
                schema: "hiring",
                table: "opening_blueprints",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}"
            );

            migrationBuilder.AddColumn<string>(
                name: "Qualifications",
                schema: "hiring",
                table: "interviewers",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}"
            );

            migrationBuilder.AddColumn<string>(
                name: "ContentJson",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}"
            );

            migrationBuilder.AddColumn<string>(
                name: "ContentJson",
                schema: "hiring",
                table: "criterion_revisions",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}"
            );

            migrationBuilder.AddColumn<string>(
                name: "LevelsJson",
                schema: "hiring",
                table: "criterion_defaults",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}"
            );
            migrationBuilder.Sql(
                """
                UPDATE hiring.openings o SET "DraftJson" = jsonb_build_object(
                    'Name', o."Name", 'Description', o."Description", 'BackgroundNotes', o."BackgroundNotes",
                    'OpeningType', CASE WHEN o."OpeningTypeSlug" IS NULL THEN NULL ELSE jsonb_build_object('Slug', o."OpeningTypeSlug", 'Revision', o."OpeningTypeRevision") END,
                    'AdditionalCriteria', COALESCE((SELECT jsonb_agg(jsonb_build_object('CriterionSlug', c."CriterionSlug", 'Revision', c."Revision") ORDER BY c."Position") FROM hiring.opening_additional_criteria c WHERE c."OrganizationId"=o."OrganizationId" AND c."OpeningId"=o."Id"), '[]'::jsonb),
                    'Requirements', COALESCE((SELECT jsonb_agg(jsonb_build_object('CriterionSlug', r."CriterionSlug", 'TargetLevelKey', r."TargetLevelKey", 'Priority', r."Priority", 'AssessmentNotes', r."AssessmentNotes", 'IsExcluded', r."IsExcluded", 'RevisionOverride', r."RevisionOverride") ORDER BY r."Position") FROM hiring.opening_requirements r WHERE r."OrganizationId"=o."OrganizationId" AND r."OpeningId"=o."Id"), '[]'::jsonb));
                UPDATE hiring.criterion_revisions r SET "ContentJson"=jsonb_build_object('Name', r."Name", 'Description', r."Description", 'Levels', COALESCE((SELECT jsonb_agg(jsonb_build_object('Key', l."Key", 'Label', l."Label", 'Description', l."Description") ORDER BY l."Position") FROM hiring.criterion_rubric_levels l WHERE l."OrganizationId"=r."OrganizationId" AND l."CriterionId"=r."CriterionId" AND l."Revision"=r."Number"), '[]'::jsonb));
                UPDATE hiring.criterion_defaults d SET "LevelsJson"=COALESCE((SELECT jsonb_agg(jsonb_build_object('Key', l."Key", 'Label', l."Label") ORDER BY l."Position") FROM hiring.criterion_default_levels l WHERE l."OrganizationId"=d."OrganizationId"), '[]'::jsonb);
                UPDATE hiring.interview_content_revisions r SET "ContentJson"=jsonb_build_object(
                    'Kind', r."Kind", 'Text', jsonb_build_object('Name', r."Text_Name", 'Prompt', r."Text_Prompt", 'Concepts', r."Text_Concepts", 'PositiveSignals', r."Text_PositiveSignals", 'RedFlags', r."Text_RedFlags", 'FollowUps', r."Text_FollowUps", 'EstimatedMinutes', r."Text_EstimatedMinutes", 'TechnologyContext', r."Text_TechnologyContext"),
                    'Criteria', COALESCE((SELECT jsonb_agg(jsonb_build_object('CriterionSlug', c."CriterionSlug", 'Revision', c."CriterionRevision", 'LevelGuidance', COALESCE((SELECT jsonb_agg(jsonb_build_object('LevelKey', l."LevelKey", 'Signals', l."Signals", 'FollowUps', l."FollowUps") ORDER BY l."Position") FROM hiring.interview_content_level_guidance l WHERE l."OrganizationId"=c."OrganizationId" AND l."ItemId"=c."ItemId" AND l."ContentRevision"=c."ContentRevision" AND l."CriterionSlug"=c."CriterionSlug"), '[]'::jsonb)) ORDER BY c."Position") FROM hiring.interview_content_criteria c WHERE c."OrganizationId"=r."OrganizationId" AND c."ItemId"=r."ItemId" AND c."ContentRevision"=r."Number"), '[]'::jsonb));
                UPDATE hiring.interviewers i SET "Qualifications"=COALESCE((SELECT jsonb_agg(jsonb_build_object('CriterionSlug', q."CriterionSlug", 'Revision', q."Revision", 'MaximumLevelKey', q."MaximumLevelKey", 'RubricFingerprint', q."RubricFingerprint", 'TechnologyContext', q."TechnologyContext") ORDER BY q."CriterionSlug") FROM hiring.interviewer_qualifications q WHERE q."OrganizationId"=i."OrganizationId" AND q."PersonId"=i."PersonId"), '[]'::jsonb);
                UPDATE hiring.opening_blueprints b SET "ContentJson"=jsonb_build_object('Name', b."Name", 'Description', b."Description", 'TotalMinutes', b."TotalMinutes", 'Sections', COALESCE((SELECT jsonb_agg(jsonb_build_object('Key', s."Key", 'Title', s."Title", 'Objective', s."Objective", 'Responsibility', s."Responsibility", 'Minutes', s."Minutes", 'CriterionSlugs', COALESCE((SELECT jsonb_agg(c."CriterionSlug" ORDER BY c."Position") FROM hiring.opening_blueprint_section_criteria c WHERE c."OrganizationId"=s."OrganizationId" AND c."OpeningId"=s."OpeningId" AND c."SectionKey"=s."Key"), '[]'::jsonb)) ORDER BY s."Position") FROM hiring.opening_blueprint_sections s WHERE s."OrganizationId"=b."OrganizationId" AND s."OpeningId"=b."OpeningId"), '[]'::jsonb));
                """
            );

            migrationBuilder.DropColumn(
                name: "Text_Name",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropTable(name: "criterion_default_levels", schema: "hiring");

            migrationBuilder.DropTable(name: "criterion_rubric_levels", schema: "hiring");

            migrationBuilder.DropTable(name: "interview_content_level_guidance", schema: "hiring");

            migrationBuilder.DropTable(name: "interviewer_qualifications", schema: "hiring");

            migrationBuilder.DropTable(name: "opening_additional_criteria", schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_blueprint_section_criteria",
                schema: "hiring"
            );

            migrationBuilder.DropTable(name: "opening_requirements", schema: "hiring");

            migrationBuilder.DropTable(name: "interview_content_criteria", schema: "hiring");

            migrationBuilder.DropTable(name: "opening_blueprint_sections", schema: "hiring");

            migrationBuilder.DropColumn(
                name: "BackgroundNotes",
                schema: "hiring",
                table: "openings"
            );

            migrationBuilder.DropColumn(name: "Description", schema: "hiring", table: "openings");

            migrationBuilder.DropColumn(
                name: "OpeningTypeRevision",
                schema: "hiring",
                table: "openings"
            );

            migrationBuilder.DropColumn(
                name: "OpeningTypeSlug",
                schema: "hiring",
                table: "openings"
            );

            migrationBuilder.DropColumn(
                name: "Description",
                schema: "hiring",
                table: "opening_blueprints"
            );

            migrationBuilder.DropColumn(
                name: "Name",
                schema: "hiring",
                table: "opening_blueprints"
            );

            migrationBuilder.DropColumn(
                name: "TotalMinutes",
                schema: "hiring",
                table: "opening_blueprints"
            );

            migrationBuilder.DropColumn(
                name: "Text_Concepts",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "Text_EstimatedMinutes",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "Text_FollowUps",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "Text_PositiveSignals",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "Text_Prompt",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "Text_RedFlags",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "Text_TechnologyContext",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.DropColumn(
                name: "Description",
                schema: "hiring",
                table: "criterion_revisions"
            );
        }
    }
}
