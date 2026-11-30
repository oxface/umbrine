using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReportingDesignationReadmission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OvertimeApproverReadmissionId",
                schema: "projects",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TimeReportReviewerReadmissionId",
                schema: "projects",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TimeReportSubstituteReviewerReadmissionId",
                schema: "projects",
                table: "projects",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OvertimeApproverReadmissionId",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "TimeReportReviewerReadmissionId",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "TimeReportSubstituteReviewerReadmissionId",
                schema: "projects",
                table: "projects");
        }
    }
}
