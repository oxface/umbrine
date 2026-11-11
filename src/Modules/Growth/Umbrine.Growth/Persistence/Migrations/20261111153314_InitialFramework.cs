using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialFramework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "growth");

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
                name: "skills",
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
                name: "ix_audit_subject_timeline",
                schema: "growth",
                table: "history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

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
                name: "history",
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
                name: "tags",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "skill_levels",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "target_profile_revisions",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "skill_revisions",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "target_profiles",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "skills",
                schema: "growth");
        }
    }
}
