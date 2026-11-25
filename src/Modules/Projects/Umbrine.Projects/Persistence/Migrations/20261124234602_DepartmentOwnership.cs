using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DepartmentOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "OwnershipVersion",
                schema: "projects",
                table: "projects",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<Guid>(
                name: "OwningDepartmentId",
                schema: "projects",
                table: "projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "OwnershipVersion",
                schema: "projects",
                table: "customer_accounts",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<Guid>(
                name: "OwningDepartmentId",
                schema: "projects",
                table: "customer_accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_OwningDepartmentId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "OwningDepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_accounts_OrganizationId_OwningDepartmentId",
                schema: "projects",
                table: "customer_accounts",
                columns: new[] { "OrganizationId", "OwningDepartmentId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_projects_OrganizationId_OwningDepartmentId",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropIndex(
                name: "IX_customer_accounts_OrganizationId_OwningDepartmentId",
                schema: "projects",
                table: "customer_accounts");

            migrationBuilder.DropColumn(
                name: "OwnershipVersion",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "OwningDepartmentId",
                schema: "projects",
                table: "projects");

            migrationBuilder.DropColumn(
                name: "OwnershipVersion",
                schema: "projects",
                table: "customer_accounts");

            migrationBuilder.DropColumn(
                name: "OwningDepartmentId",
                schema: "projects",
                table: "customer_accounts");
        }
    }
}
