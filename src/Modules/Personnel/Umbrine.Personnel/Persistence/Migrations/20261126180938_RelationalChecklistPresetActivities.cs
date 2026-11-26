using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelationalChecklistPresetActivities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateIndex(
                name: "IX_checklist_preset_activities_OrganizationId_PresetId_Position",
                schema: "personnel",
                table: "checklist_preset_activities",
                columns: new[] { "OrganizationId", "PresetId", "Position" });
            migrationBuilder.Sql("""
                INSERT INTO personnel.checklist_preset_activities
                    ("OrganizationId", "Id", "PresetId", "Position", "Title", "WorkingDayOffset", "Kind")
                SELECT preset."OrganizationId", gen_random_uuid(), preset."Id", (activity.ordinality - 1)::integer,
                    activity.value->>'Title', (activity.value->>'WorkingDayOffset')::integer, CASE activity.value->>'Kind' WHEN 'External' THEN 1 WHEN 'DirectManager' THEN 2 END
                FROM personnel.onboarding_presets AS preset
                CROSS JOIN LATERAL jsonb_array_elements(preset."Activities") WITH ORDINALITY AS activity(value, ordinality);
                """);

            migrationBuilder.DropColumn(
                name: "Activities",
                schema: "personnel",
                table: "onboarding_presets");


        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<JsonDocument>(
                name: "Activities",
                schema: "personnel",
                table: "onboarding_presets",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.Sql("""
                UPDATE personnel.onboarding_presets AS preset
                SET "Activities" = COALESCE((
                    SELECT jsonb_agg(jsonb_build_object('Title', activity."Title", 'WorkingDayOffset', activity."WorkingDayOffset", 'Kind', CASE activity."Kind" WHEN 1 THEN 'External' WHEN 2 THEN 'DirectManager' END) ORDER BY activity."Position")
                    FROM personnel.checklist_preset_activities AS activity
                    WHERE activity."OrganizationId" = preset."OrganizationId" AND activity."PresetId" = preset."Id"
                ), '[]'::jsonb);
                """);

            migrationBuilder.DropTable(
                name: "checklist_preset_activities",
                schema: "personnel");

        }
    }
}
