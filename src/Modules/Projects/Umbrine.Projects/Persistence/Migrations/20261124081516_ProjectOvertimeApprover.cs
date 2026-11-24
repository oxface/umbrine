using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjectOvertimeApprover : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OvertimeApproverPersonId",
                schema: "projects",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_OvertimeApproverPersonId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "OvertimeApproverPersonId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_projects_OrganizationId_OvertimeApproverPersonId",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "OvertimeApproverPersonId",
                schema: "projects",
                table: "projects");
        }
    }
}
