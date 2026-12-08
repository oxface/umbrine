using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotificationEmailEligibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EmailEnabledSince",
                schema: "access",
                table: "workflow_email_preferences",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AdmittedAt",
                schema: "access",
                table: "memberships",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            // Existing memberships count as admitted at upgrade time, so earlier activity is not
            // emailed. New rows always supply their admission time, so the default is not kept.
            migrationBuilder.Sql("ALTER TABLE access.memberships ALTER COLUMN \"AdmittedAt\" DROP DEFAULT;");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NotificationEmailSince",
                schema: "access",
                table: "accounts",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailEnabledSince",
                schema: "access",
                table: "workflow_email_preferences");

            migrationBuilder.DropColumn(
                name: "AdmittedAt",
                schema: "access",
                table: "memberships");

            migrationBuilder.DropColumn(
                name: "NotificationEmailSince",
                schema: "access",
                table: "accounts");
        }
    }
}
