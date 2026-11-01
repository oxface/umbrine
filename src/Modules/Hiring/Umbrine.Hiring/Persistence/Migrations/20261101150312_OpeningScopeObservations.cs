using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OpeningScopeObservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RatingScaleJson",
                schema: "hiring",
                table: "opening_conversations",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");
            migrationBuilder.AddColumn<string>(
                name: "CatalogueJson",
                schema: "hiring",
                table: "opening_conversations",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<string>(
                name: "TypeCatalogueJson",
                schema: "hiring",
                table: "opening_conversations",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RatingScaleJson",
                schema: "hiring",
                table: "opening_conversations");
            migrationBuilder.DropColumn(
                name: "CatalogueJson",
                schema: "hiring",
                table: "opening_conversations");

            migrationBuilder.DropColumn(
                name: "TypeCatalogueJson",
                schema: "hiring",
                table: "opening_conversations");
        }
    }
}
