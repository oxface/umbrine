using System.Text.Json.Serialization;

namespace Umbrine.TimeReporting.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ReportingDeadlineRollover>))]
public enum ReportingDeadlineRollover
{
    KeepDate = 1,
    PreviousWorkingDay = 2,
    NextWorkingDay = 3,
}

public sealed record WeeklyReportingDeadline(
    DayOfWeek Day,
    TimeOnly LocalTime,
    bool FollowingWeek = false,
    ReportingDeadlineRollover Rollover = ReportingDeadlineRollover.KeepDate
);

public sealed record MonthEndReportingDeadline(
    int DaysBeforeEnd,
    TimeOnly LocalTime,
    bool WorkingDays = false,
    ReportingDeadlineRollover Rollover = ReportingDeadlineRollover.KeepDate
);

public sealed record ReportingDeadlineOverride(
    ReportingCoveragePeriod Period,
    DateOnly PeriodStart,
    DateOnly DueOn,
    TimeOnly LocalTime
);

public sealed record ReportingDeadlines(
    WeeklyReportingDeadline? Weekly,
    MonthEndReportingDeadline? MonthEnd,
    IReadOnlyList<ReportingDeadlineOverride>? Overrides = null,
    int? ReminderLeadHours = null
);

public sealed record PreviewReportingDeadline(
    ReportingCoveragePeriod Period,
    DateOnly? Date,
    ReportingDeadlines? Deadlines
);

public sealed record ReportingDeadlinePreview(
    DateOnly StartsOn,
    DateOnly EndsOn,
    ReportingDeadline? Deadline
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
