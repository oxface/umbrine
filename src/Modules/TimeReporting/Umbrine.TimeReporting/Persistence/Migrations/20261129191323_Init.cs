using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Umbrine.TimeReporting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "time_reporting");

            migrationBuilder.CreateTable(
                name: "absence_reconciliations",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    AbsenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceVersion = table.Column<long>(type: "bigint", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    OriginalMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    ReportingMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Before = table.Column<string>(type: "jsonb", nullable: false),
                    After = table.Column<string>(type: "jsonb", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_absence_reconciliations", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "draft_assistants",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    MonthStart = table.Column<DateOnly>(type: "date", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    State = table.Column<string>(type: "json", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_draft_assistants", x => new { x.OrganizationId, x.OwnerId, x.PersonId, x.MonthStart });
                });

            migrationBuilder.CreateTable(
                name: "entries",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ReallocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    MonthStart = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ConfirmedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CorrectionReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Hours = table.Column<decimal>(type: "numeric", nullable: false),
                    IsProvisional = table.Column<bool>(type: "boolean", nullable: false),
                    OriginalEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ArticleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArticleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_entries", x => new { x.OrganizationId, x.Id });
                    table.CheckConstraint("ck_entries_hours", "(\"OriginalEntryId\" IS NULL AND \"CorrectionReason\" IS NULL AND \"Hours\" > 0)\nOR (\"OriginalEntryId\" IS NOT NULL AND \"CorrectionReason\" IS NOT NULL\n    AND \"Hours\" <> 0 AND \"WorkDate\" < \"MonthStart\" AND NOT \"IsProvisional\")");
                    table.CheckConstraint("ck_entries_reallocation_reference", "\"ReallocationId\" IS NULL OR \"OriginalEntryId\" IS NOT NULL");
                });

            migrationBuilder.CreateTable(
                name: "history",
                schema: "time_reporting",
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
                name: "leave_entries",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedHours = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    IsPaid = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leave_entries", x => new { x.OrganizationId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "month_closures",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    MonthStart = table.Column<DateOnly>(type: "date", nullable: false),
                    ClosedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpectedHours = table.Column<decimal>(type: "numeric", nullable: false),
                    ApprovedWorkHours = table.Column<decimal>(type: "numeric", nullable: false),
                    AcceptedAbsenceHours = table.Column<decimal>(type: "numeric", nullable: false),
                    ProvisionalLeaveHours = table.Column<decimal>(type: "numeric", nullable: false),
                    AbsenceBasis = table.Column<string>(type: "jsonb", nullable: true),
                    Absences = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_month_closures", x => new { x.OrganizationId, x.PersonId, x.MonthStart });
                });

            migrationBuilder.CreateTable(
                name: "settings",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Policy = table.Column<string>(type: "jsonb", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    WeeklyDeadlineDay = table.Column<int>(type: "integer", nullable: true),
                    WeeklyDeadlineTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    MonthEndDeadlineOffset = table.Column<int>(type: "integer", nullable: true),
                    MonthEndDeadlineTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    DeadlineRevisions = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settings", x => x.OrganizationId);
                });

            migrationBuilder.CreateTable(
                name: "entry_history",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReturnReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CorrectionReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Hours = table.Column<decimal>(type: "numeric", nullable: false),
                    IsProvisional = table.Column<bool>(type: "boolean", nullable: false),
                    OriginalEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ArticleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArticleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_entry_history", x => new { x.OrganizationId, x.EntryId, x.Position });
                    table.ForeignKey(
                        name: "FK_entry_history_entries_OrganizationId_EntryId",
                        columns: x => new { x.OrganizationId, x.EntryId },
                        principalSchema: "time_reporting",
                        principalTable: "entries",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "overtime_requests",
                schema: "time_reporting",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    EntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    AdvanceRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    AdjustmentMonth = table.Column<DateOnly>(type: "date", nullable: true),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    Hours = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DecidedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecisionReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    ArticleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    EntryHours = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_overtime_requests", x => new { x.OrganizationId, x.Id });
                    table.CheckConstraint("CK_overtime_requests_positive_hours", "\"Hours\" > 0");
                    table.CheckConstraint("CK_overtime_requests_work_context", "(\"EntryId\" IS NULL AND \"EntryHours\" IS NULL AND \"ArticleName\" IS NULL\n    AND \"AdjustmentMonth\" IS NULL AND \"AdvanceRequestId\" IS NULL)\nOR (\"EntryId\" IS NOT NULL AND \"EntryHours\" IS NOT NULL AND \"ArticleName\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_overtime_requests_entries_OrganizationId_EntryId",
                        columns: x => new { x.OrganizationId, x.EntryId },
                        principalSchema: "time_reporting",
                        principalTable: "entries",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_overtime_requests_overtime_requests_OrganizationId_AdvanceR~",
                        columns: x => new { x.OrganizationId, x.AdvanceRequestId },
                        principalSchema: "time_reporting",
                        principalTable: "overtime_requests",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_absence_reconciliations_OrganizationId_PersonId_AbsenceId_O~",
                schema: "time_reporting",
                table: "absence_reconciliations",
                columns: new[] { "OrganizationId", "PersonId", "AbsenceId", "OriginalMonth", "SourceVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_absence_reconciliations_OrganizationId_ReportingMonth_Status",
                schema: "time_reporting",
                table: "absence_reconciliations",
                columns: new[] { "OrganizationId", "ReportingMonth", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_entries_OrganizationId_PersonId_MonthStart",
                schema: "time_reporting",
                table: "entries",
                columns: new[] { "OrganizationId", "PersonId", "MonthStart" });

            migrationBuilder.CreateIndex(
                name: "IX_entries_OrganizationId_ReallocationId",
                schema: "time_reporting",
                table: "entries",
                columns: new[] { "OrganizationId", "ReallocationId" },
                filter: "\"ReallocationId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_audit_subject_timeline",
                schema: "time_reporting",
                table: "history",
                columns: new[] { "tenant_key", "subject_type", "subject_key", "occurred_at", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_leave_entries_OrganizationId_PersonId_StartsOn",
                schema: "time_reporting",
                table: "leave_entries",
                columns: new[] { "OrganizationId", "PersonId", "StartsOn" });

            migrationBuilder.CreateIndex(
                name: "IX_overtime_requests_OrganizationId_AdvanceRequestId",
                schema: "time_reporting",
                table: "overtime_requests",
                columns: new[] { "OrganizationId", "AdvanceRequestId" });

            migrationBuilder.CreateIndex(
                name: "IX_overtime_requests_OrganizationId_EntryId",
                schema: "time_reporting",
                table: "overtime_requests",
                columns: new[] { "OrganizationId", "EntryId" });

            migrationBuilder.CreateIndex(
                name: "IX_overtime_requests_OrganizationId_PersonId_WeekStart",
                schema: "time_reporting",
                table: "overtime_requests",
                columns: new[] { "OrganizationId", "PersonId", "WeekStart" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "absence_reconciliations",
                schema: "time_reporting");

            migrationBuilder.DropTable(
                name: "draft_assistants",
                schema: "time_reporting");

            migrationBuilder.DropTable(
                name: "entry_history",
                schema: "time_reporting");

            migrationBuilder.DropTable(
                name: "history",
                schema: "time_reporting");

            migrationBuilder.DropTable(
                name: "leave_entries",
                schema: "time_reporting");

            migrationBuilder.DropTable(
                name: "month_closures",
                schema: "time_reporting");

            migrationBuilder.DropTable(
                name: "overtime_requests",
                schema: "time_reporting");

            migrationBuilder.DropTable(
                name: "settings",
                schema: "time_reporting");

            migrationBuilder.DropTable(
                name: "entries",
                schema: "time_reporting");
        }
    }
}
