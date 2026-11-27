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

    public ReportingDeadlineRevision[]? DeadlineRevisions { get; private set; }

    private ReportingDeadlines LegacyDeadlines =>
        new(
            WeeklyDeadlineDay is { } day && WeeklyDeadlineTime is { } weeklyTime
                ? new(day, weeklyTime)
                : null,
            MonthEndDeadlineOffset is { } offset && MonthEndDeadlineTime is { } monthEndTime
                ? new(offset, monthEndTime)
                : null
        );

    private ReportingDeadlines Deadlines => DeadlineRevisions?[^1].Rules ?? LegacyDeadlines;

    internal ReportingDeadlines DeadlinesFor(
        ReportingCoveragePeriod period,
        ReportingDateRange range
    ) =>
        DeadlineRevisions
            ?.LastOrDefault(revision =>
                ReportingDateRange.For(period, revision.EffectiveOn).StartsOn <= range.StartsOn
            )
            ?.Rules
        ?? LegacyDeadlines;

    internal ReportingDeadlines PreviewDeadlinesFor(
        ReportingCoveragePeriod period,
        ReportingDateRange range,
        DateOnly today,
        ReportingDeadlines? draft
    ) =>
        HasDeadlineHistory && range.StartsOn < ReportingDateRange.For(period, today).StartsOn
            ? DeadlinesFor(period, range)
            : draft ?? new(null, null);

    private bool HasDeadlineHistory =>
        DeadlineRevisions is not null
        || WeeklyDeadlineDay.HasValue
        || MonthEndDeadlineOffset.HasValue;

    internal void Replace(
        ReportingPolicy policy,
        ReportingDeadlines? deadlines,
        long expectedVersion,
        DateOnly today
    )
    {
        if (expectedVersion != Version)
            throw new TimeReportingSettingsConflictException();

        ReportingDeadlineSchedule.Validate(deadlines);

        Policy = policy;
        ReplaceDeadlines(deadlines ?? new(null, null), today);
        Version++;
    }

    private void ReplaceDeadlines(ReportingDeadlines next, DateOnly today)
    {
        var previous = Deadlines;
        if (
            previous.Weekly == next.Weekly
            && previous.MonthEnd == next.MonthEnd
            && (previous.ReminderLeadHours ?? 24) == (next.ReminderLeadHours ?? 24)
            && (previous.Overrides ?? []).SequenceEqual(next.Overrides ?? [])
        )
            return;

        if (!HasDeadlineHistory)
        {
            DeadlineRevisions = [new(DateOnly.MinValue, next)];
            return;
        }

        var history = DeadlineRevisions ?? [new(DateOnly.MinValue, previous)];
        DeadlineRevisions =
            history[^1].EffectiveOn == today
                ? [.. history[..^1], new(today, next)]
                : [.. history, new(today, next)];
    }

    internal TimeReportingSettings ToSettings() =>
        new(Policy.DefaultWeeklyHours, Policy.PersonalTargets, Policy.Mappings, Version, Deadlines);
}
