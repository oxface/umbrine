using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectSubstituteTimeReportReviewer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TimeReportSubstituteReviewerPersonId",
                schema: "projects",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_TimeReportSubstituteReviewerPersonId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "TimeReportSubstituteReviewerPersonId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_projects_time_report_reviewers",
                schema: "projects",
                table: "projects",
                sql: "\"TimeReportSubstituteReviewerPersonId\" IS NULL\n    OR (\"TimeReportReviewerPersonId\" IS NOT NULL\n        AND \"TimeReportSubstituteReviewerPersonId\" <> \"TimeReportReviewerPersonId\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_projects_OrganizationId_TimeReportSubstituteReviewerPersonId",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropCheckConstraint(
                name: "CK_projects_time_report_reviewers",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "TimeReportSubstituteReviewerPersonId",
                schema: "projects",
                table: "projects");
        }
    }
}
