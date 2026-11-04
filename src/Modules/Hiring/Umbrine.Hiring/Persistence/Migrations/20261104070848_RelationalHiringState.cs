using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelationalHiringState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Text_Prompt",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Prompt"
            );
            migrationBuilder.RenameColumn(
                name: "Text_Concepts",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Concepts"
            );
            migrationBuilder.RenameColumn(
                name: "Text_PositiveSignals",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "PositiveSignals"
            );
            migrationBuilder.RenameColumn(
                name: "Text_RedFlags",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "RedFlags"
            );
            migrationBuilder.RenameColumn(
                name: "Text_FollowUps",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "FollowUps"
            );
            migrationBuilder.RenameColumn(
                name: "Text_EstimatedMinutes",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "EstimatedMinutes"
            );
            migrationBuilder.RenameColumn(
                name: "Text_TechnologyContext",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "TechnologyContext"
            );
            migrationBuilder.Sql(
                "UPDATE hiring.interview_content_revisions SET \"Name\" = \"Text_Name\""
            );
            migrationBuilder.DropColumn(
                name: "Text_Name",
                schema: "hiring",
                table: "interview_content_revisions"
            );

            migrationBuilder.AddColumn<string>(
                name: "Concepts",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<int>(
                name: "EstimatedMinutes",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "integer",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "FollowUps",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "PositiveSignals",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "Prompt",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "RedFlags",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );

            migrationBuilder.AddColumn<string>(
                name: "TechnologyContext",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "text",
                nullable: true
            );

            migrationBuilder.CreateTable(
                name: "interview_content_exclusion_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExclusionId = table.Column<Guid>(type: "uuid", nullable: false),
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
                        "PK_interview_content_exclusion_criteria",
                        x => new
                        {
                            x.OrganizationId,
                            x.ExclusionId,
                            x.CriterionSlug,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_interview_content_exclusion_criteria_interview_content_excl~",
                        columns: x => new { x.OrganizationId, x.ExclusionId },
                        principalSchema: "hiring",
                        principalTable: "interview_content_exclusions",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "interview_content_exclusion_guidance",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExclusionId = table.Column<Guid>(type: "uuid", nullable: false),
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
                        "PK_interview_content_exclusion_guidance",
                        x => new
                        {
                            x.OrganizationId,
                            x.ExclusionId,
                            x.CriterionSlug,
                            x.LevelKey,
                        }
                    );
                    table.ForeignKey(
                        name: "FK_interview_content_exclusion_guidance_interview_content_excl~",
                        columns: x => new
                        {
                            x.OrganizationId,
                            x.ExclusionId,
                            x.CriterionSlug,
                        },
                        principalSchema: "hiring",
                        principalTable: "interview_content_exclusion_criteria",
                        principalColumns: new[]
                        {
                            "OrganizationId",
                            "ExclusionId",
                            "CriterionSlug",
                        },
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.Sql(
                """
                UPDATE hiring.interview_content_exclusions SET
                    "Name" = "ContentJson"->'Text'->>'Name',
                    "Prompt" = "ContentJson"->'Text'->>'Prompt',
                    "Concepts" = "ContentJson"->'Text'->>'Concepts',
                    "PositiveSignals" = "ContentJson"->'Text'->>'PositiveSignals',
                    "RedFlags" = "ContentJson"->'Text'->>'RedFlags',
                    "FollowUps" = "ContentJson"->'Text'->>'FollowUps',
                    "EstimatedMinutes" = ("ContentJson"->'Text'->>'EstimatedMinutes')::integer,
                    "TechnologyContext" = "ContentJson"->'Text'->>'TechnologyContext';
                INSERT INTO hiring.interview_content_exclusion_criteria ("OrganizationId", "ExclusionId", "CriterionSlug", "CriterionRevision", "Position")
                SELECT e."OrganizationId", e."Id", c.value->>'CriterionSlug', (c.value->>'Revision')::integer, (c.ordinality-1)::integer
                FROM hiring.interview_content_exclusions e CROSS JOIN LATERAL jsonb_array_elements(e."ContentJson"->'Criteria') WITH ORDINALITY c;
                INSERT INTO hiring.interview_content_exclusion_guidance ("OrganizationId", "ExclusionId", "CriterionSlug", "LevelKey", "Signals", "FollowUps", "Position")
                SELECT e."OrganizationId", e."Id", c.value->>'CriterionSlug', l.value->>'LevelKey', l.value->>'Signals', l.value->>'FollowUps', (l.ordinality-1)::integer
                FROM hiring.interview_content_exclusions e CROSS JOIN LATERAL jsonb_array_elements(e."ContentJson"->'Criteria') c
                CROSS JOIN LATERAL jsonb_array_elements(c.value->'LevelGuidance') WITH ORDINALITY l;
                """
            );

            migrationBuilder.DropColumn(
                name: "ContentJson",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentJson",
                schema: "hiring",
                table: "interview_content_exclusions",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}"
            );
            migrationBuilder.Sql(
                """
                UPDATE hiring.interview_content_exclusions e SET "ContentJson"=jsonb_build_object(
                    'Text', jsonb_build_object('Name', e."Name", 'Prompt', e."Prompt", 'Concepts', e."Concepts", 'PositiveSignals', e."PositiveSignals", 'RedFlags', e."RedFlags", 'FollowUps', e."FollowUps", 'EstimatedMinutes', e."EstimatedMinutes", 'TechnologyContext', e."TechnologyContext"),
                    'Criteria', COALESCE((SELECT jsonb_agg(jsonb_build_object('CriterionSlug', c."CriterionSlug", 'Revision', c."CriterionRevision", 'LevelGuidance', COALESCE((SELECT jsonb_agg(jsonb_build_object('LevelKey', l."LevelKey", 'Signals', l."Signals", 'FollowUps', l."FollowUps") ORDER BY l."Position") FROM hiring.interview_content_exclusion_guidance l WHERE l."OrganizationId"=c."OrganizationId" AND l."ExclusionId"=c."ExclusionId" AND l."CriterionSlug"=c."CriterionSlug"), '[]'::jsonb)) ORDER BY c."Position") FROM hiring.interview_content_exclusion_criteria c WHERE c."OrganizationId"=e."OrganizationId" AND c."ExclusionId"=e."Id"), '[]'::jsonb));
                """
            );
            migrationBuilder.DropTable(
                name: "interview_content_exclusion_guidance",
                schema: "hiring"
            );
            migrationBuilder.DropTable(
                name: "interview_content_exclusion_criteria",
                schema: "hiring"
            );
            migrationBuilder.DropColumn(
                name: "Name",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
            migrationBuilder.DropColumn(
                name: "Prompt",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
            migrationBuilder.DropColumn(
                name: "Concepts",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
            migrationBuilder.DropColumn(
                name: "PositiveSignals",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
            migrationBuilder.DropColumn(
                name: "RedFlags",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
            migrationBuilder.DropColumn(
                name: "FollowUps",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
            migrationBuilder.DropColumn(
                name: "EstimatedMinutes",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
            migrationBuilder.DropColumn(
                name: "TechnologyContext",
                schema: "hiring",
                table: "interview_content_exclusions"
            );
            migrationBuilder.RenameColumn(
                name: "Prompt",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Text_Prompt"
            );
            migrationBuilder.RenameColumn(
                name: "Concepts",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Text_Concepts"
            );
            migrationBuilder.RenameColumn(
                name: "PositiveSignals",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Text_PositiveSignals"
            );
            migrationBuilder.RenameColumn(
                name: "RedFlags",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Text_RedFlags"
            );
            migrationBuilder.RenameColumn(
                name: "FollowUps",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Text_FollowUps"
            );
            migrationBuilder.RenameColumn(
                name: "EstimatedMinutes",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Text_EstimatedMinutes"
            );
            migrationBuilder.RenameColumn(
                name: "TechnologyContext",
                schema: "hiring",
                table: "interview_content_revisions",
                newName: "Text_TechnologyContext"
            );
            migrationBuilder.AddColumn<string>(
                name: "Text_Name",
                schema: "hiring",
                table: "interview_content_revisions",
                type: "text",
                nullable: false,
                defaultValue: ""
            );
            migrationBuilder.Sql(
                "UPDATE hiring.interview_content_revisions SET \"Text_Name\" = \"Name\""
            );
        }
    }
}
