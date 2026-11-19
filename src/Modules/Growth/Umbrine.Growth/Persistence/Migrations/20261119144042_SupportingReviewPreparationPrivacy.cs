using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SupportingReviewPreparationPrivacy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EmployeePreparationPrivate",
                schema: "growth",
                table: "performance_reviews",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmployeePreparationPrivate",
                schema: "growth",
                table: "performance_reviews");
        }
    }
}
