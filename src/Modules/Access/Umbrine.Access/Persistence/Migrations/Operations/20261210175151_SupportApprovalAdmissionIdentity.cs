using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations.Operations
{
    /// <inheritdoc />
    public partial class SupportApprovalAdmissionIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "EffectiveReadmissionId",
                schema: "access",
                table: "support_sessions",
                newName: "EffectiveAdmissionId");

            migrationBuilder.RenameColumn(
                name: "ApproverReadmissionId",
                schema: "access",
                table: "support_sessions",
                newName: "ApproverAdmissionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "EffectiveAdmissionId",
                schema: "access",
                table: "support_sessions",
                newName: "EffectiveReadmissionId");

            migrationBuilder.RenameColumn(
                name: "ApproverAdmissionId",
                schema: "access",
                table: "support_sessions",
                newName: "ApproverReadmissionId");
        }
    }
}
