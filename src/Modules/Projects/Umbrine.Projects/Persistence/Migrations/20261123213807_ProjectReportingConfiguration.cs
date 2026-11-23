using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectReportingConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ArticlesRevision",
                schema: "projects",
                table: "projects",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<Guid>(
                name: "TimeReportReviewerPersonId",
                schema: "projects",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_TimeReportReviewerPersonId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "TimeReportReviewerPersonId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_projects_OrganizationId_TimeReportReviewerPersonId",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "ArticlesRevision",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "TimeReportReviewerPersonId",
                schema: "projects",
                table: "projects");
        }
    }
}
