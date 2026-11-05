using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CandidateInterviewPreparation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "interview_preparations",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    SourceVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TotalMinutes = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_preparations", x => new { x.OrganizationId, x.ConsiderationId });
                    table.ForeignKey(
                        name: "FK_interview_preparations_considerations_OrganizationId_Consid~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "considerations",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "interview_preparation_sections",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Objective = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Responsibility = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Minutes = table.Column<int>(type: "integer", nullable: true),
                    CriterionSlugs = table.Column<string[]>(type: "text[]", nullable: false),
                    ParticipantIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_preparation_sections", x => new { x.OrganizationId, x.ConsiderationId, x.Key });
                    table.ForeignKey(
                        name: "FK_interview_preparation_sections_interview_preparations_Organ~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId },
                        principalSchema: "hiring",
                        principalTable: "interview_preparations",
                        principalColumns: new[] { "OrganizationId", "ConsiderationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "interview_preparation_materials",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsiderationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interview_preparation_materials", x => new { x.OrganizationId, x.ConsiderationId, x.SectionKey, x.Slug });
                    table.ForeignKey(
                        name: "FK_interview_preparation_materials_interview_preparation_secti~",
                        columns: x => new { x.OrganizationId, x.ConsiderationId, x.SectionKey },
                        principalSchema: "hiring",
                        principalTable: "interview_preparation_sections",
                        principalColumns: new[] { "OrganizationId", "ConsiderationId", "Key" },
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "interview_preparation_materials",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_preparation_sections",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "interview_preparations",
                schema: "hiring");
        }
    }
}
