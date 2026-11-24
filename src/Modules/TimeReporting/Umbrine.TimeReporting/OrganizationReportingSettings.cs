using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed class OrganizationReportingSettings
{
    private OrganizationReportingSettings() { }

    internal OrganizationReportingSettings(Guid organizationId) => OrganizationId = organizationId;

    public Guid OrganizationId { get; private set; }
    public ReportingPolicy Policy { get; private set; } = ReportingPolicy.Initial;
    public long Version { get; private set; }

    public DayOfWeek? WeeklyDeadlineDay { get; private set; }
    public TimeOnly? WeeklyDeadlineTime { get; private set; }
    public int? MonthEndDeadlineOffset { get; private set; }
    public TimeOnly? MonthEndDeadlineTime { get; private set; }

    internal ReportingDeadlines Deadlines =>
        new(
            WeeklyDeadlineDay is { } day && WeeklyDeadlineTime is { } weeklyTime
                ? new(day, weeklyTime)
                : null,
            MonthEndDeadlineOffset is { } offset && MonthEndDeadlineTime is { } monthEndTime
                ? new(offset, monthEndTime)
                : null
        );

    internal void Replace(
        ReportingPolicy policy,
        ReportingDeadlines? deadlines,
        long expectedVersion
    )
    {
        if (expectedVersion != Version)
            throw new TimeReportingSettingsConflictException();

        ReportingDeadlineSchedule.Validate(deadlines);

        Policy = policy;
        WeeklyDeadlineDay = deadlines?.Weekly?.Day;
        WeeklyDeadlineTime = deadlines?.Weekly?.LocalTime;
        MonthEndDeadlineOffset = deadlines?.MonthEnd?.DaysBeforeEnd;
        MonthEndDeadlineTime = deadlines?.MonthEnd?.LocalTime;
        Version++;
    }

    internal TimeReportingSettings ToSettings() =>
        new(Policy.DefaultWeeklyHours, Policy.PersonalTargets, Policy.Mappings, Version, Deadlines);
}
