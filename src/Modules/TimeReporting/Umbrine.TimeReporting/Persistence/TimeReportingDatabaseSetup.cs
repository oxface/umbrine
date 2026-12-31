using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Umbrine.TimeReporting.Persistence;

public static class TimeReportingDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken cancellationToken
    )
    {
        await using var db = TimeReportingDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(cancellationToken);
        if (!provisionRuntime)
            return;

        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA time_reporting TO umbrine_customer;
            GRANT SELECT, INSERT ON time_reporting.draft_assistants TO umbrine_customer;
            GRANT UPDATE ("State", "Version") ON time_reporting.draft_assistants TO umbrine_customer;
            GRANT SELECT, INSERT, DELETE ON time_reporting.entries TO umbrine_customer;
            GRANT UPDATE (
                "WorkDate", "Hours", "IsProvisional", "ProjectId", "ProjectName",
                "ArticleId", "ArticleName", "CorrectionReason", "Status",
                "ConfirmedByUserId", "ConfirmedAt", "Version"
            ) ON time_reporting.entries TO umbrine_customer;
            GRANT SELECT, INSERT ON time_reporting.entry_history TO umbrine_customer;
            GRANT SELECT, INSERT ON time_reporting.leave_entries TO umbrine_customer;
            GRANT UPDATE ("Status", "Version") ON time_reporting.leave_entries TO umbrine_customer;
            GRANT SELECT, INSERT ON time_reporting.settings TO umbrine_customer;
            GRANT SELECT, INSERT ON time_reporting.history TO umbrine_customer;
            GRANT UPDATE ("Policy", "Version", "WeeklyDeadlineDay", "WeeklyDeadlineTime",
                "MonthEndDeadlineOffset", "MonthEndDeadlineTime", "DeadlineRevisions") ON time_reporting.settings TO umbrine_customer;
            GRANT SELECT, INSERT ON time_reporting.overtime_requests TO umbrine_customer;
            GRANT SELECT, INSERT ON time_reporting.month_closures TO umbrine_customer;
            GRANT SELECT, INSERT ON time_reporting.absence_reconciliations TO umbrine_customer;
            GRANT UPDATE ("Status", "Version", "After", "ApprovedAt", "ApprovedByUserId")
                ON time_reporting.absence_reconciliations TO umbrine_customer;
            GRANT UPDATE (
                "Status", "DecisionReason", "DecidedAt", "DecidedByUserId", "Version",
                "WeekStart", "ProjectName", "ArticleName", "WorkDate", "EntryHours",
                "VoidedAt", "VoidedByUserId"
            ) ON time_reporting.overtime_requests TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(cancellationToken);
    }
}
