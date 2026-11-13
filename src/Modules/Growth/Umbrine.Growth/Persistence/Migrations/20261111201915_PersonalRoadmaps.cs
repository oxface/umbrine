using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonalRoadmaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "roadmaps",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Content = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmaps", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "roadmap_objectives",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoadmapId = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletionDescription = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    CancellationReason = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    Content = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_objectives", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_roadmap_objectives_roadmaps_OrganizationId_RoadmapId",
                        columns: x => new { x.OrganizationId, x.RoadmapId },
                        principalSchema: "growth",
                        principalTable: "roadmaps",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_roadmap_objectives_OrganizationId_RoadmapId",
                schema: "growth",
                table: "roadmap_objectives",
                columns: new[] { "OrganizationId", "RoadmapId" });

            migrationBuilder.CreateIndex(
                name: "IX_roadmap_objectives_OrganizationId_Slug",
                schema: "growth",
                table: "roadmap_objectives",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_roadmaps_OrganizationId_PersonId",
                schema: "growth",
                table: "roadmaps",
                columns: new[] { "OrganizationId", "PersonId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "roadmap_objectives",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmaps",
                schema: "growth");
        }
    }
}
