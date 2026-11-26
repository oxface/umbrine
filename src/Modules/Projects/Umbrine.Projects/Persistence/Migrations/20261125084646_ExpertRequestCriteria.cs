using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpertRequestCriteria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeploymentContext",
                schema: "projects",
                table: "expert_requests",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreferredProvider",
                schema: "projects",
                table: "expert_requests",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "Technologies",
                schema: "projects",
                table: "expert_requests",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeploymentContext",
                schema: "projects",
                table: "expert_requests");

            migrationBuilder.DropColumn(
                name: "PreferredProvider",
                schema: "projects",
                table: "expert_requests");

            migrationBuilder.DropColumn(
                name: "Technologies",
                schema: "projects",
                table: "expert_requests");
        }
    }
}
