using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InterviewContentTechnologyContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "technologies",
                schema: "hiring");

            migrationBuilder.DropColumn(
                name: "TechnologyKeys",
                schema: "hiring",
                table: "interview_content_batches");

            migrationBuilder.AddColumn<string>(
                name: "TechnologyContext",
                schema: "hiring",
                table: "interview_content_batches",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TechnologyContext",
                schema: "hiring",
                table: "interview_content_batches");

            migrationBuilder.AddColumn<string[]>(
                name: "TechnologyKeys",
                schema: "hiring",
                table: "interview_content_batches",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.CreateTable(
                name: "technologies",
                schema: "hiring",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "C"),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false, collation: "C")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_technologies", x => new { x.OrganizationId, x.Key });
                });

            migrationBuilder.CreateIndex(
                name: "IX_technologies_OrganizationId_NormalizedName",
                schema: "hiring",
                table: "technologies",
                columns: new[] { "OrganizationId", "NormalizedName" },
                unique: true);
        }
    }
}
