using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordExistingEmployment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_employment_periods_OrganizationId_SourceId",
                schema: "personnel",
                table: "employment_periods");

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                schema: "personnel",
                table: "employment_periods",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<int>(
                name: "ExistingSource",
                schema: "personnel",
                table: "employment_periods",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_employment_periods_OrganizationId_SourceId",
                schema: "personnel",
                table: "employment_periods",
                columns: new[] { "OrganizationId", "SourceId" },
                unique: true,
                filter: "\"SourceId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_employment_period_source",
                schema: "personnel",
                table: "employment_periods",
                sql: "(\"SourceId\" IS NOT NULL) <> (\"ExistingSource\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM personnel.employment_periods WHERE "ExistingSource" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Existing employment has been recorded. Restore a pre-migration backup to roll back this schema.';
                    END IF;
                END $$;
                """
            );

            migrationBuilder.DropIndex(
                name: "IX_employment_periods_OrganizationId_SourceId",
                schema: "personnel",
                table: "employment_periods");

            migrationBuilder.DropCheckConstraint(
                name: "ck_employment_period_source",
                schema: "personnel",
                table: "employment_periods");

            migrationBuilder.DropColumn(
                name: "ExistingSource",
                schema: "personnel",
                table: "employment_periods");

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                schema: "personnel",
                table: "employment_periods",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_employment_periods_OrganizationId_SourceId",
                schema: "personnel",
                table: "employment_periods",
                columns: new[] { "OrganizationId", "SourceId" },
                unique: true);
        }
    }
}
