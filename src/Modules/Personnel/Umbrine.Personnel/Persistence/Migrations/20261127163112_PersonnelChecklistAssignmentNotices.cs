﻿using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonnelChecklistAssignmentNotices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AssignmentOccurrence",
                schema: "personnel",
                table: "onboarding_activities",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AssignmentOpenedAt",
                schema: "personnel",
                table: "onboarding_activities",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM personnel.workflow_notification_receipts
                WHERE "Kind" IN ('checklist.Onboarding', 'checklist.Offboarding');
                """
            );

            migrationBuilder.DropColumn(
                name: "AssignmentOccurrence",
                schema: "personnel",
                table: "onboarding_activities");

            migrationBuilder.DropColumn(
                name: "AssignmentOpenedAt",
                schema: "personnel",
                table: "onboarding_activities");
        }
    }
}
