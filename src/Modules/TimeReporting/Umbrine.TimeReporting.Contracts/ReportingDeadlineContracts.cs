using System.Text.Json.Serialization;

namespace Umbrine.TimeReporting.Contracts;

public sealed record WeeklyReportingDeadline(DayOfWeek Day, TimeOnly LocalTime);

public sealed record MonthEndReportingDeadline(int DaysBeforeEnd, TimeOnly LocalTime);

public sealed record ReportingDeadlines(
    WeeklyReportingDeadline? Weekly,
    MonthEndReportingDeadline? MonthEnd
);

public sealed record ReportingDeadline(DateTimeOffset DueAt, string TimeZoneId);

[JsonConverter(typeof(JsonStringEnumConverter<ReportingDeadlineStatus>))]
public enum ReportingDeadlineStatus
{
    Due = 1,
    Overdue = 2,
    Complete = 3,
    CompletedLate = 4,
}
