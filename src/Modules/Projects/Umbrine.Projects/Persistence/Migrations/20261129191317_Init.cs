using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.Projects.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "projects");

            migrationBuilder.CreateTable(
                name: "customer_accounts",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ImportSourceKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true, collation: "C"),
                    OwningDepartmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OwnershipVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_accounts", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "expert_requests",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterName = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Technologies = table.Column<string[]>(type: "text[]", nullable: false),
                    DeploymentContext = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    PreferredProvider = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ExpectedEffortHours = table.Column<decimal>(type: "numeric", nullable: true),
                    ExpectedEffortCadence = table.Column<int>(type: "integer", nullable: true),
                    InterestDeadline = table.Column<DateOnly>(type: "date", nullable: true),
                    OpportunityClosed = table.Column<bool>(type: "boolean", nullable: false),
                    OpportunityAudiencePersonIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    IsCancelled = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expert_requests", x => new { x.OrganizationId, x.Id });
                    table.CheckConstraint("ck_expert_request_dates", "\"EndsOn\" IS NOT NULL AND \"EndsOn\" >= \"StartsOn\"");
                    table.CheckConstraint("ck_expert_request_effort", "(\"ExpectedEffortHours\" IS NULL AND \"ExpectedEffortCadence\" IS NULL)\nOR (\"ExpectedEffortHours\" IS NOT NULL AND \"ExpectedEffortHours\" > 0\n    AND \"ExpectedEffortCadence\" IS NOT NULL AND \"ExpectedEffortCadence\" IN (1, 2))");
                });

            migrationBuilder.CreateTable(
                name: "history",
                schema: "projects",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actor_kind = table.Column<int>(type: "integer", nullable: false),
                    actor_key = table.Column<string>(type: "text", nullable: true),
                    initiator_kind = table.Column<int>(type: "integer", nullable: true),
                    initiator_key = table.Column<string>(type: "text", nullable: true),
                    source = table.Column<string>(type: "text", nullable: false),
                    action = table.Column<string>(type: "text", nullable: false),
                    subject_type = table.Column<string>(type: "text", nullable: false),
                    subject_key = table.Column<string>(type: "text", nullable: true),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    details = table.Column<JsonElement>(type: "jsonb", nullable: false),
                    reason_code = table.Column<string>(type: "text", nullable: true),
                    tenant_key = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_history", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "teams",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teams", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "projects",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ImportSourceKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true, collation: "C"),
                    CustomerAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    TimeReportReviewerPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    TimeReportSubstituteReviewerPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    ManagerPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    OvertimeApproverPersonId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    EndedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CancellationReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ArticlesRevision = table.Column<long>(type: "bigint", nullable: false),
                    OwningDepartmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnershipVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_projects", x => new { x.OrganizationId, x.Id });
                    table.CheckConstraint("CK_projects_time_report_reviewers", "\"TimeReportSubstituteReviewerPersonId\" IS NULL\n    OR (\"TimeReportReviewerPersonId\" IS NOT NULL\n        AND \"TimeReportSubstituteReviewerPersonId\" <> \"TimeReportReviewerPersonId\")");
                    table.ForeignKey(
                        name: "FK_projects_customer_accounts_OrganizationId_CustomerAccountId",
                        columns: x => new { x.OrganizationId, x.CustomerAccountId },
                        principalSchema: "projects",
                        principalTable: "customer_accounts",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "expert_interests",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expert_interests", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_expert_interests_expert_requests_OrganizationId_RequestId",
                        columns: x => new { x.OrganizationId, x.RequestId },
                        principalSchema: "projects",
                        principalTable: "expert_requests",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "team_members",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_team_members", x => new { x.OrganizationId, x.TeamId, x.PersonId });
                    table.ForeignKey(
                        name: "FK_team_members_teams_OrganizationId_TeamId",
                        columns: x => new { x.OrganizationId, x.TeamId },
                        principalSchema: "projects",
                        principalTable: "teams",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "articles",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_articles", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_articles_projects_OrganizationId_ProjectId",
                        columns: x => new { x.OrganizationId, x.ProjectId },
                        principalSchema: "projects",
                        principalTable: "projects",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assignments",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Responsibility = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ImportSourceKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true, collation: "C"),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assignments", x => new { x.OrganizationId, x.Id });
                    table.CheckConstraint("ck_assignments_dates", "\"EndsOn\" IS NULL OR \"EndsOn\" >= \"StartsOn\"");
                    table.ForeignKey(
                        name: "FK_assignments_projects_OrganizationId_ProjectId",
                        columns: x => new { x.OrganizationId, x.ProjectId },
                        principalSchema: "projects",
                        principalTable: "projects",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_teams",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_teams", x => new { x.OrganizationId, x.TeamId, x.ProjectId });
                    table.ForeignKey(
                        name: "FK_project_teams_projects_OrganizationId_ProjectId",
                        columns: x => new { x.OrganizationId, x.ProjectId },
                        principalSchema: "projects",
                        principalTable: "projects",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_project_teams_teams_OrganizationId_TeamId",
                        columns: x => new { x.OrganizationId, x.TeamId },
                        principalSchema: "projects",
                        principalTable: "teams",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assignment_requests",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecisionNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assignment_requests", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_assignment_requests_assignments_OrganizationId_AssignmentId",
                        columns: x => new { x.OrganizationId, x.AssignmentId },
                        principalSchema: "projects",
                        principalTable: "assignments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "expert_invitations",
                schema: "projects",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    RespondedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AssignmentId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_expert_invitations", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_expert_invitations_assignments_OrganizationId_AssignmentId",
                        columns: x => new { x.OrganizationId, x.AssignmentId },
                        principalSchema: "projects",
                        principalTable: "assignments",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_expert_invitations_expert_requests_OrganizationId_RequestId",
                        columns: x => new { x.OrganizationId, x.RequestId },
                        principalSchema: "projects",
                        principalTable: "expert_requests",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_articles_OrganizationId_ProjectId",
                schema: "projects",
                table: "articles",
                columns: new[] { "OrganizationId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_assignment_requests_OrganizationId_AssignmentId",
                schema: "projects",
                table: "assignment_requests",
                columns: new[] { "OrganizationId", "AssignmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_assignment_requests_OrganizationId_PersonId_RequestedAt",
                schema: "projects",
                table: "assignment_requests",
                columns: new[] { "OrganizationId", "PersonId", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_assignments_OrganizationId_ProjectId",
                schema: "projects",
                table: "assignments",
                columns: new[] { "OrganizationId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "ux_assignments_import_source_key",
                schema: "projects",
                table: "assignments",
                columns: new[] { "OrganizationId", "ImportSourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_accounts_OrganizationId_OwningDepartmentId",
                schema: "projects",
                table: "customer_accounts",
                columns: new[] { "OrganizationId", "OwningDepartmentId" });

            migrationBuilder.CreateIndex(
                name: "ux_customer_accounts_import_source_key",
                schema: "projects",
                table: "customer_accounts",
                columns: new[] { "OrganizationId", "ImportSourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_expert_interest_request_person",
                schema: "projects",
                table: "expert_interests",
                columns: new[] { "OrganizationId", "RequestId", "PersonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_expert_invitations_OrganizationId_AssignmentId",
                schema: "projects",
                table: "expert_invitations",
                columns: new[] { "OrganizationId", "AssignmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_expert_invitations_OrganizationId_RequestId_PersonId",
                schema: "projects",
                table: "expert_invitations",
                columns: new[] { "OrganizationId", "RequestId", "PersonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_expert_invitations_OrganizationId_UserId_Status",
                schema: "projects",
                table: "expert_invitations",
                columns: new[] { "OrganizationId", "UserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_expert_requests_OrganizationId_RequesterUserId_Id",
                schema: "projects",
                table: "expert_requests",
                columns: new[] { "OrganizationId", "RequesterUserId", "Id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_subject_timeline",
                schema: "projects",
                table: "history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_project_teams_OrganizationId_ProjectId",
                schema: "projects",
                table: "project_teams",
                columns: new[] { "OrganizationId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_CustomerAccountId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "CustomerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_OvertimeApproverPersonId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "OvertimeApproverPersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_OwningDepartmentId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "OwningDepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_TimeReportReviewerPersonId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "TimeReportReviewerPersonId" });

            migrationBuilder.CreateIndex(
                name: "IX_projects_OrganizationId_TimeReportSubstituteReviewerPersonId",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "TimeReportSubstituteReviewerPersonId" });

            migrationBuilder.CreateIndex(
                name: "ux_projects_import_source_key",
                schema: "projects",
                table: "projects",
                columns: new[] { "OrganizationId", "ImportSourceKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "articles",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "assignment_requests",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "expert_interests",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "expert_invitations",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "history",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "project_teams",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "team_members",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "assignments",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "expert_requests",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "teams",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "projects",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "customer_accounts",
                schema: "projects");
        }
    }
}
