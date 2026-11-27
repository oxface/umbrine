using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelationalAssessorCapabilities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LinkedEvidence",
                schema: "growth",
                table: "assessor_capability_profiles");

            migrationBuilder.DropColumn(
                name: "SkillIds",
                schema: "growth",
                table: "assessor_capability_profiles");

            migrationBuilder.DropColumn(
                name: "TagIds",
                schema: "growth",
                table: "assessor_capability_profiles");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessor_capability_evidence",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessor_capability_skills",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "assessor_capability_tags",
                schema: "growth");

            migrationBuilder.AddColumn<JsonDocument>(
                name: "LinkedEvidence",
                schema: "growth",
                table: "assessor_capability_profiles",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<Guid[]>(
                name: "SkillIds",
                schema: "growth",
                table: "assessor_capability_profiles",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.AddColumn<Guid[]>(
                name: "TagIds",
                schema: "growth",
                table: "assessor_capability_profiles",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);
        }
    }
}
