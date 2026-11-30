using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations.Operations
{
    /// <inheritdoc />
    public partial class BindSupportApprovalToAdmission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ApproverReadmissionId",
                schema: "access",
                table: "support_sessions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EffectiveReadmissionId",
                schema: "access",
                table: "support_sessions",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApproverReadmissionId",
                schema: "access",
                table: "support_sessions");

            migrationBuilder.DropColumn(
                name: "EffectiveReadmissionId",
                schema: "access",
                table: "support_sessions");
        }
    }
}
