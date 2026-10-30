using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OpeningTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "opening_types",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DraftNumber = table.Column<int>(type: "integer", nullable: true),
                    PublishedNumber = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_types", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "opening_type_revisions",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "C"),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    BackgroundNotes = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_type_revisions", x => new { x.OrganizationId, x.OpeningTypeId, x.Number });
                    table.ForeignKey(
                        name: "FK_opening_type_revisions_opening_types_OrganizationId_Opening~",
                        columns: x => new { x.OrganizationId, x.OpeningTypeId },
                        principalSchema: "hiring",
                        principalTable: "opening_types",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "opening_type_criteria",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpeningTypeRevision = table.Column<int>(type: "integer", nullable: false),
                    CriterionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriterionSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    CriterionRevision = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_opening_type_criteria", x => new { x.OrganizationId, x.OpeningTypeId, x.OpeningTypeRevision, x.CriterionId });
                    table.ForeignKey(
                        name: "FK_opening_type_criteria_criterion_revisions_OrganizationId_Cr~",
                        columns: x => new { x.OrganizationId, x.CriterionId, x.CriterionRevision },
                        principalSchema: "hiring",
                        principalTable: "criterion_revisions",
                        principalColumns: new[] { "OrganizationId", "CriterionId", "Number" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_opening_type_criteria_opening_type_revisions_OrganizationId~",
                        columns: x => new { x.OrganizationId, x.OpeningTypeId, x.OpeningTypeRevision },
                        principalSchema: "hiring",
                        principalTable: "opening_type_revisions",
                        principalColumns: new[] { "OrganizationId", "OpeningTypeId", "Number" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_opening_type_criteria_OrganizationId_CriterionId_CriterionR~",
                schema: "hiring",
                table: "opening_type_criteria",
                columns: new[] { "OrganizationId", "CriterionId", "CriterionRevision" });

            migrationBuilder.CreateIndex(
                name: "IX_opening_types_OrganizationId_Slug",
                schema: "hiring",
                table: "opening_types",
                columns: new[] { "OrganizationId", "Slug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "opening_type_criteria",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_type_revisions",
                schema: "hiring");

            migrationBuilder.DropTable(
                name: "opening_types",
                schema: "hiring");
        }
    }
}
