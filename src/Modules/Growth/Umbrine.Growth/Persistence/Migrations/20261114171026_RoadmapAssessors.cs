using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoadmapAssessors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "roadmap_assessor_sets",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_assessor_sets", x => new { x.OrganizationId, x.RoadmapId });
                    table.ForeignKey(
                        name: "FK_roadmap_assessor_sets_roadmaps_OrganizationId_RoadmapId",
                        columns: x => new { x.OrganizationId, x.RoadmapId },
                        principalSchema: "growth",
                        principalTable: "roadmaps",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "roadmap_assessors",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_assessors", x => new { x.OrganizationId, x.RoadmapId, x.UserId });
                    table.ForeignKey(
                        name: "FK_roadmap_assessors_roadmap_assessor_sets_OrganizationId_Road~",
                        columns: x => new { x.OrganizationId, x.RoadmapId },
                        principalSchema: "growth",
                        principalTable: "roadmap_assessor_sets",
                        principalColumns: new[] { "OrganizationId", "RoadmapId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_roadmap_assessors_OrganizationId_UserId_PersonId",
                schema: "growth",
                table: "roadmap_assessors",
                columns: new[] { "OrganizationId", "UserId", "PersonId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "roadmap_assessors",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmap_assessor_sets",
                schema: "growth");
        }
    }
}
