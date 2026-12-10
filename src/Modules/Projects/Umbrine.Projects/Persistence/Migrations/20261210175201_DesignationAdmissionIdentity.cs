using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DesignationAdmissionIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TimeReportSubstituteReviewerReadmissionId",
                schema: "projects",
                table: "projects",
                newName: "TimeReportSubstituteReviewerAdmissionId");

            migrationBuilder.RenameColumn(
                name: "TimeReportReviewerReadmissionId",
                schema: "projects",
                table: "projects",
                newName: "TimeReportReviewerAdmissionId");

            migrationBuilder.RenameColumn(
                name: "OvertimeApproverReadmissionId",
                schema: "projects",
                table: "projects",
                newName: "OvertimeApproverAdmissionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TimeReportSubstituteReviewerAdmissionId",
                schema: "projects",
                table: "projects",
                newName: "TimeReportSubstituteReviewerReadmissionId");

            migrationBuilder.RenameColumn(
                name: "TimeReportReviewerAdmissionId",
                schema: "projects",
                table: "projects",
                newName: "TimeReportReviewerReadmissionId");

            migrationBuilder.RenameColumn(
                name: "OvertimeApproverAdmissionId",
                schema: "projects",
                table: "projects",
                newName: "OvertimeApproverReadmissionId");
        }
    }
}
