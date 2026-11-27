using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Growth.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class V1ReviewScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "first_review_targets",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_first_review_targets", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "performance_review_requests",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DecisionReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ReviewId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance_review_requests", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_performance_review_requests_performance_reviews_Organizatio~",
                        columns: x => new { x.OrganizationId, x.ReviewId },
                        principalSchema: "growth",
                        principalTable: "performance_reviews",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "review_cadence_choices",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_cadence_choices", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "review_meeting_plans",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlannerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlannedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_meeting_plans", x => new { x.OrganizationId, x.PersonId });
                });

            migrationBuilder.CreateTable(
                name: "review_recurrence_settings",
                schema: "growth",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    IntervalMonths = table.Column<int>(type: "integer", nullable: false),
                    PreparationLeadMonths = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CareerLevelsJson = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'[]'::jsonb")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_recurrence_settings", x => x.OrganizationId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_performance_review_requests_OrganizationId_PersonId_Request~",
                schema: "growth",
                table: "performance_review_requests",
                columns: new[] { "OrganizationId", "PersonId", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_review_requests_OrganizationId_ReviewId",
                schema: "growth",
                table: "performance_review_requests",
                columns: new[] { "OrganizationId", "ReviewId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_review_meeting_plans_OrganizationId_PlannerUserId_PlannedOn",
                schema: "growth",
                table: "review_meeting_plans",
                columns: new[] { "OrganizationId", "PlannerUserId", "PlannedOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "first_review_targets",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "performance_review_requests",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_cadence_choices",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_meeting_plans",
                schema: "growth");

            migrationBuilder.DropTable(
                name: "review_recurrence_settings",
                schema: "growth");
        }
    }
}
