using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FlexibleReportingDeadlines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeadlineRevisions",
                schema: "time_reporting",
                table: "settings",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeadlineRevisions",
                schema: "time_reporting",
                table: "settings");
        }
    }
}
