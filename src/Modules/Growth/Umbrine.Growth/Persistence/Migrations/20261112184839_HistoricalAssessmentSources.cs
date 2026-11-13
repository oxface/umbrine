using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HistoricalAssessmentSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
                name: "assessment_skills",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "historical_assessments",
                schema: "growth");
        }
    }
}
