using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelationalExperienceState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Context",
                schema: "growth",
                table: "experience_entries",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "EndsOn",
                schema: "growth",
                table: "experience_entries",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "Frequency",
                schema: "growth",
                table: "experience_entries",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Responsibilities",
                schema: "growth",
                table: "experience_entries",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "StartsOn",
                schema: "growth",
                table: "experience_entries",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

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

            // Copy current editable values before removing the document; retained source/audit snapshots are untouched.
            migrationBuilder.Sql("""
                UPDATE growth.experience_entries
                SET "Title" = "Content"->>'Title', "Context" = "Content"->>'Context',
                    "StartsOn" = ("Content"->>'StartsOn')::date, "EndsOn" = ("Content"->>'EndsOn')::date,
                    "Frequency" = "Content"->>'Frequency', "Responsibilities" = "Content"->>'Responsibilities';
                INSERT INTO growth.experience_skills
                    ("OrganizationId", "EntryId", "Position", "SkillId", "SkillSlug", "SkillName", "ActiveMonths")
                SELECT entry."OrganizationId", entry."Id", (item.ordinality - 1)::integer,
                    skill."Id", item.value->>'SkillSlug', item.value->>'SkillName', (item.value->>'ActiveMonths')::numeric
                FROM growth.experience_entries entry
                CROSS JOIN LATERAL jsonb_array_elements(entry."Content"->'Skills') WITH ORDINALITY item(value, ordinality)
                LEFT JOIN growth.skills skill ON skill."OrganizationId" = entry."OrganizationId" AND skill."Slug" = item.value->>'SkillSlug';
                INSERT INTO growth.experience_evidence ("OrganizationId", "EntryId", "Position", "Label", "Url", "SuppliedText")
                SELECT entry."OrganizationId", entry."Id", (item.ordinality - 1)::integer,
                    item.value->>'Label', item.value->>'Url', item.value->>'SuppliedText'
                FROM growth.experience_entries entry
                CROSS JOIN LATERAL jsonb_array_elements(entry."Content"->'Evidence') WITH ORDINALITY item(value, ordinality);
                """);

            migrationBuilder.DropColumn(
                name: "Content",
                schema: "growth",
                table: "experience_entries");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<JsonDocument>(
                name: "Content",
                schema: "growth",
                table: "experience_entries",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'{}'::jsonb");

            migrationBuilder.Sql("""
                UPDATE growth.experience_entries entry SET "Content" = jsonb_build_object(
                    'Title', entry."Title", 'Context', entry."Context", 'StartsOn', entry."StartsOn", 'EndsOn', entry."EndsOn",
                    'Frequency', entry."Frequency", 'Responsibilities', entry."Responsibilities",
                    'Skills', COALESCE((SELECT jsonb_agg(jsonb_build_object('SkillSlug', skill."SkillSlug", 'SkillName', skill."SkillName", 'ActiveMonths', skill."ActiveMonths") ORDER BY skill."Position") FROM growth.experience_skills skill WHERE skill."OrganizationId" = entry."OrganizationId" AND skill."EntryId" = entry."Id"), '[]'::jsonb),
                    'Evidence', COALESCE((SELECT jsonb_agg(jsonb_build_object('Label', evidence."Label", 'Url', evidence."Url", 'SuppliedText', evidence."SuppliedText") ORDER BY evidence."Position") FROM growth.experience_evidence evidence WHERE evidence."OrganizationId" = entry."OrganizationId" AND evidence."EntryId" = entry."Id"), '[]'::jsonb));
                """);

            migrationBuilder.DropTable(
                name: "experience_evidence",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "experience_skills",
                schema: "growth");

            migrationBuilder.DropColumn(
                name: "Context",
                schema: "growth",
                table: "experience_entries");

            migrationBuilder.DropColumn(
                name: "EndsOn",
                schema: "growth",
                table: "experience_entries");

            migrationBuilder.DropColumn(
                name: "Frequency",
                schema: "growth",
                table: "experience_entries");

            migrationBuilder.DropColumn(
                name: "Responsibilities",
                schema: "growth",
                table: "experience_entries");

            migrationBuilder.DropColumn(
                name: "StartsOn",
                schema: "growth",
                table: "experience_entries");

        }
    }
}
