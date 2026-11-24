using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdvanceOvertimeAuthorization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "EntryId",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "EntryHours",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "numeric(4,2)",
                precision: 4,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(4,2)",
                oldPrecision: 4,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "ArticleName",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<Guid>(
                name: "AdvanceRequestId",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_overtime_requests_OrganizationId_AdvanceRequestId",
                schema: "time_reporting",
                table: "overtime_requests",
                columns: new[] { "OrganizationId", "AdvanceRequestId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_overtime_requests_work_context",
                schema: "time_reporting",
                table: "overtime_requests",
                sql: "(\"EntryId\" IS NULL AND \"EntryHours\" IS NULL AND \"ArticleName\" IS NULL\n    AND \"AdjustmentMonth\" IS NULL AND \"AdvanceRequestId\" IS NULL)\nOR (\"EntryId\" IS NOT NULL AND \"EntryHours\" IS NOT NULL AND \"ArticleName\" IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_overtime_requests_overtime_requests_OrganizationId_AdvanceR~",
                schema: "time_reporting",
                table: "overtime_requests",
                columns: new[] { "OrganizationId", "AdvanceRequestId" },
                principalSchema: "time_reporting",
                principalTable: "overtime_requests",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_overtime_requests_overtime_requests_OrganizationId_AdvanceR~",
                schema: "time_reporting",
                table: "overtime_requests");

            migrationBuilder.DropIndex(
                name: "IX_overtime_requests_OrganizationId_AdvanceRequestId",
                schema: "time_reporting",
                table: "overtime_requests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_overtime_requests_work_context",
                schema: "time_reporting",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "AdvanceRequestId",
                schema: "time_reporting",
                table: "overtime_requests");

            migrationBuilder.AlterColumn<Guid>(
                name: "EntryId",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "EntryHours",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "numeric(4,2)",
                precision: 4,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(4,2)",
                oldPrecision: 4,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ArticleName",
                schema: "time_reporting",
                table: "overtime_requests",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
