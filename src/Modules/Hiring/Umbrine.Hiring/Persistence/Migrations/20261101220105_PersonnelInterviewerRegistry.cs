using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Hiring.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonnelInterviewerRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The prototype used application-account IDs. Never reinterpret stored selections as Personnel IDs.
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM hiring.interviewer_expertise)
                        OR EXISTS (SELECT 1 FROM hiring.opening_interviewer_pools)
                    THEN RAISE EXCEPTION 'The prototype interviewer tables contain data. Resolve those disposable registrations explicitly before applying the Personnel registry migration.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropPrimaryKey(
                name: "PK_interviewer_expertise",
                schema: "hiring",
                table: "interviewer_expertise");

            migrationBuilder.DropColumn(
                name: "CriterionSlugs",
                schema: "hiring",
                table: "interviewer_expertise");

            migrationBuilder.RenameTable(
                name: "interviewer_expertise",
                schema: "hiring",
                newName: "interviewers",
                newSchema: "hiring");

            migrationBuilder.RenameColumn(
                name: "UserIds",
                schema: "hiring",
                table: "opening_interviewer_pools",
                newName: "PersonIds");

            migrationBuilder.RenameColumn(
                name: "UserId",
                schema: "hiring",
                table: "interviewers",
                newName: "PersonId");

            migrationBuilder.AddColumn<bool>(
                name: "IsAcceptingInterviews",
                schema: "hiring",
                table: "interviewers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PersonSlug",
                schema: "hiring",
                table: "interviewers",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Qualifications",
                schema: "hiring",
                table: "interviewers",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddPrimaryKey(
                name: "PK_interviewers",
                schema: "hiring",
                table: "interviewers",
                columns: new[] { "OrganizationId", "PersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_interviewers_OrganizationId_PersonSlug",
                schema: "hiring",
                table: "interviewers",
                columns: new[] { "OrganizationId", "PersonSlug" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_interviewers",
                schema: "hiring",
                table: "interviewers");

            migrationBuilder.DropIndex(
                name: "IX_interviewers_OrganizationId_PersonSlug",
                schema: "hiring",
                table: "interviewers");

            migrationBuilder.DropColumn(
                name: "IsAcceptingInterviews",
                schema: "hiring",
                table: "interviewers");

            migrationBuilder.DropColumn(
                name: "PersonSlug",
                schema: "hiring",
                table: "interviewers");

            migrationBuilder.DropColumn(
                name: "Qualifications",
                schema: "hiring",
                table: "interviewers");

            migrationBuilder.RenameTable(
                name: "interviewers",
                schema: "hiring",
                newName: "interviewer_expertise",
                newSchema: "hiring");

            migrationBuilder.RenameColumn(
                name: "PersonIds",
                schema: "hiring",
                table: "opening_interviewer_pools",
                newName: "UserIds");

            migrationBuilder.RenameColumn(
                name: "PersonId",
                schema: "hiring",
                table: "interviewer_expertise",
                newName: "UserId");

            migrationBuilder.AddColumn<string[]>(
                name: "CriterionSlugs",
                schema: "hiring",
                table: "interviewer_expertise",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddPrimaryKey(
                name: "PK_interviewer_expertise",
                schema: "hiring",
                table: "interviewer_expertise",
                columns: new[] { "OrganizationId", "UserId" });
        }
    }
}
