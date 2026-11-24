using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonAffiliations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "affiliation_timelines",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_affiliation_timelines", x => new { x.OrganizationId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_affiliation_timelines_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "affiliations",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PreviousPeriodId = table.Column<Guid>(type: "uuid", nullable: true),
                    PreviousEndsOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_affiliations", x => new { x.OrganizationId, x.PersonId, x.Id });
                    table.ForeignKey(
                        name: "FK_affiliations_affiliation_timelines_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "affiliation_timelines",
                        principalColumns: new[] { "OrganizationId", "PersonId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_affiliations_OrganizationId_DefinitionId",
                schema: "personnel",
                table: "affiliations",
                columns: new[] { "OrganizationId", "DefinitionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "affiliations",
                schema: "personnel");

            migrationBuilder.DropTable(
                name: "affiliation_timelines",
                schema: "personnel");
        }
    }
}
