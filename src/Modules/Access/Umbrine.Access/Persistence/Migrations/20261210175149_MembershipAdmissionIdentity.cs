using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Access.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MembershipAdmissionIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ReadmissionId",
                schema: "access",
                table: "memberships",
                newName: "AdmissionId");

            // Readmitted memberships keep their identifier; every other admission gets its own.
            migrationBuilder.Sql(
                """
                UPDATE access.memberships SET "AdmissionId" = gen_random_uuid() WHERE "AdmissionId" IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "AdmissionId",
                schema: "access",
                table: "memberships",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "AdmissionId",
                schema: "access",
                table: "memberships",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.RenameColumn(
                name: "AdmissionId",
                schema: "access",
                table: "memberships",
                newName: "ReadmissionId");
        }
    }
}
