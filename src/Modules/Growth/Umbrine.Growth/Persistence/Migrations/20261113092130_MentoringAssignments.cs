using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MentoringAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "roadmap_participant_sets",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_participant_sets", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "roadmap_participants",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ParticipantPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadmap_participants", x => new { x.OrganizationId, x.PersonId, x.UserId, x.Kind });
                    table.ForeignKey(
                        name: "FK_roadmap_participants_roadmap_participant_sets_OrganizationI~",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "growth",
                        principalTable: "roadmap_participant_sets",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_roadmap_participants_OrganizationId_UserId_ParticipantPerso~",
                schema: "growth",
                table: "roadmap_participants",
                columns: new[] { "OrganizationId", "UserId", "ParticipantPersonId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "roadmap_participants",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "roadmap_participant_sets",
                schema: "growth");
        }
    }
}
