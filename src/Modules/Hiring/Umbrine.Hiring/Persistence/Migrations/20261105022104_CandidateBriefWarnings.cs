using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CandidateBriefWarnings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "candidate_brief_warnings",
                schema: "hiring");
        }
    }
}
