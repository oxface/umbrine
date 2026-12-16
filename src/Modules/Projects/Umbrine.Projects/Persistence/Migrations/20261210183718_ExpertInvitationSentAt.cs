using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpertInvitationSentAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SentAt",
                schema: "projects",
                table: "expert_invitations",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            // Existing invitations count toward the migration day's budget; new rows always set it.
            migrationBuilder.Sql(
                """ALTER TABLE projects.expert_invitations ALTER COLUMN "SentAt" DROP DEFAULT;""");

            migrationBuilder.CreateIndex(
                name: "IX_expert_invitations_OrganizationId_SentAt",
                schema: "projects",
                table: "expert_invitations",
                columns: new[] { "OrganizationId", "SentAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_expert_invitations_OrganizationId_SentAt",
                schema: "projects",
                table: "expert_invitations");

            migrationBuilder.DropColumn(
                name: "SentAt",
                schema: "projects",
                table: "expert_invitations");
        }
    }
}
