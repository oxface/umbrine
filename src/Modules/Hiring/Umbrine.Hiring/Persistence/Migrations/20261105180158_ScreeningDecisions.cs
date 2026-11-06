using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ScreeningDecisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ScreeningDecision_BasisVersion",
                schema: "hiring",
                table: "considerations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScreeningDecision_BriefSourceVersion",
                schema: "hiring",
                table: "considerations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ScreeningDecision_ConsiderationVersion",
                schema: "hiring",
                table: "considerations",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ScreeningDecision_DecidedAt",
                schema: "hiring",
                table: "considerations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ScreeningDecision_DecidedBy",
                schema: "hiring",
                table: "considerations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScreeningDecision_Outcome",
                schema: "hiring",
                table: "considerations",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScreeningDecision_Reason",
                schema: "hiring",
                table: "considerations",
                type: "character varying(8000)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ScreeningDecision_WasBriefStale",
                schema: "hiring",
                table: "considerations",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScreeningDecision_BasisVersion",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.DropColumn(
                name: "ScreeningDecision_BriefSourceVersion",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.DropColumn(
                name: "ScreeningDecision_ConsiderationVersion",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.DropColumn(
                name: "ScreeningDecision_DecidedAt",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.DropColumn(
                name: "ScreeningDecision_DecidedBy",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.DropColumn(
                name: "ScreeningDecision_Outcome",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.DropColumn(
                name: "ScreeningDecision_Reason",
                schema: "hiring",
                table: "considerations");

            migrationBuilder.DropColumn(
                name: "ScreeningDecision_WasBriefStale",
                schema: "hiring",
                table: "considerations");
        }
    }
}
