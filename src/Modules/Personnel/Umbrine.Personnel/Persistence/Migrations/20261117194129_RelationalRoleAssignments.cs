using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Personnel.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RelationalRoleAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "role_assignments",
                schema: "personnel",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    ProfileSlug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ProfileRevision = table.Column<int>(type: "integer", nullable: false),
                    ProfileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    JobTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CareerLevel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_assignments", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_role_assignments_people_OrganizationId_PersonId",
                        columns: x => new { x.OrganizationId, x.PersonId },
                        principalSchema: "personnel",
                        principalTable: "people",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            // Retain assignment identity, dates and insertion order before removing the editable document.
            migrationBuilder.Sql("""
                INSERT INTO personnel.role_assignments
                    ("OrganizationId", "PersonId", "Id", "Position", "ProfileSlug", "ProfileRevision", "ProfileName", "JobTitle", "CareerLevel", "StartsOn", "EndsOn")
                SELECT person."OrganizationId", person."Id", (item.value->>'Id')::uuid, (item.ordinality - 1)::integer,
                    item.value->'Profile'->>'Slug', (item.value->'Profile'->>'Revision')::integer, item.value->'Profile'->>'Name',
                    item.value->>'JobTitle', item.value->>'CareerLevel', (item.value->>'StartsOn')::date, (item.value->>'EndsOn')::date
                FROM personnel.people person
                CROSS JOIN LATERAL jsonb_array_elements(person."RoleAssignments") WITH ORDINALITY item(value, ordinality);
                """);

            migrationBuilder.DropColumn(
                name: "RoleAssignments",
                schema: "personnel",
                table: "people");

            migrationBuilder.CreateIndex(
                name: "IX_role_assignments_OrganizationId_PersonId_Position",
                schema: "personnel",
                table: "role_assignments",
                columns: new[] { "OrganizationId", "PersonId", "Position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<JsonDocument>(
                name: "RoleAssignments",
                schema: "personnel",
                table: "people",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.Sql("""
                UPDATE personnel.people person SET "RoleAssignments" = COALESCE((
                    SELECT jsonb_agg(jsonb_build_object(
                        'Id', assignment."Id", 'Profile', jsonb_build_object('Slug', assignment."ProfileSlug", 'Revision', assignment."ProfileRevision", 'Name', assignment."ProfileName"),
                        'JobTitle', assignment."JobTitle", 'CareerLevel', assignment."CareerLevel", 'StartsOn', assignment."StartsOn", 'EndsOn', assignment."EndsOn"
                    ) ORDER BY assignment."Position")
                    FROM personnel.role_assignments assignment
                    WHERE assignment."OrganizationId" = person."OrganizationId" AND assignment."PersonId" = person."Id"
                ), '[]'::jsonb);
                """);

            migrationBuilder.DropTable(
                name: "role_assignments",
                schema: "personnel");

        }
    }
}
