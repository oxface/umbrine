using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordEmploymentCorrections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OriginalVerifiedSource",
                schema: "personnel",
                table: "employment_periods",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "OriginalVerifiedStartOn",
                schema: "personnel",
                table: "employment_periods",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "employment_corrections",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PeriodId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousStartOn = table.Column<DateOnly>(type: "date", nullable: false),
                    PreviousSource = table.Column<int>(type: "integer", nullable: false),
                    PreviousEndOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ProposedStartOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ProposedSource = table.Column<int>(type: "integer", nullable: false),
                    EvidenceReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ProposedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Resolution = table.Column<int>(type: "integer", nullable: true),
                    ResolvedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employment_corrections", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_employment_corrections_employment_periods_OrganizationId_Pe~",
                        columns: x => new { x.OrganizationId, x.PersonId, x.PeriodId },
                        principalSchema: "personnel",
                        principalTable: "employment_periods",
                        principalColumns: new[] { "OrganizationId", "PersonId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_employment_corrections_OrganizationId_PersonId_PeriodId",
                schema: "personnel",
                table: "employment_corrections",
                columns: new[] { "OrganizationId", "PersonId", "PeriodId" },
                unique: true,
                filter: "\"Resolution\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "employment_corrections",
                schema: "personnel");

            migrationBuilder.DropColumn(
                name: "OriginalVerifiedSource",
                schema: "personnel",
                table: "employment_periods");

            migrationBuilder.DropColumn(
                name: "OriginalVerifiedStartOn",
                schema: "personnel",
                table: "employment_periods");
        }
    }
}
