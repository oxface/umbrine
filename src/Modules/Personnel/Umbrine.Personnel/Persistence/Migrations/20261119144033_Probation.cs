using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Probation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                name: "probation_cases",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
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
                name: "IX_probation_cases_OrganizationId_PersonId",
                schema: "personnel",
                table: "probation_cases",
                columns: new[] { "OrganizationId", "PersonId" },
                unique: true,
                filter: "\"State\" = 1");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
                name: "probation_cases",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "probation_presets",
                schema: "personnel");
        }
    }
}
