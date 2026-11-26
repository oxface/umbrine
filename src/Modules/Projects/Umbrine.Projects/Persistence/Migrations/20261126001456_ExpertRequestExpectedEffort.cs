using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpertRequestExpectedEffort : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExpectedEffortCadence",
                schema: "projects",
                table: "expert_requests",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ExpectedEffortHours",
                schema: "projects",
                table: "expert_requests",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_expert_request_effort",
                schema: "projects",
                table: "expert_requests",
                sql: "(\"ExpectedEffortHours\" IS NULL AND \"ExpectedEffortCadence\" IS NULL)\nOR (\"ExpectedEffortHours\" IS NOT NULL AND \"ExpectedEffortHours\" > 0\n    AND \"ExpectedEffortCadence\" IS NOT NULL AND \"ExpectedEffortCadence\" IN (1, 2))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_expert_request_effort",
                schema: "projects",
                table: "expert_requests");

            migrationBuilder.DropColumn(
                name: "ExpectedEffortCadence",
                schema: "projects",
                table: "expert_requests");

            migrationBuilder.DropColumn(
                name: "ExpectedEffortHours",
                schema: "projects",
                table: "expert_requests");
        }
    }
}
