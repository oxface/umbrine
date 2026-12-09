using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    private async Task AddReportingDeadlineNoticesAsync(
        List<WorkflowNotice> notices,
        PersonnelDirectoryEntry person,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        if (!person.IsAvailable)
            return;

        var calendar = await organizations.GetWorkingCalendarConfigurationAsync(cancellationToken);
        var today = TodayIn(calendar, now);
        var settings = await ReadReportingSettingsAsync(cancellationToken);
        DateTimeOffset? linkedAt = null;
        var cycles = Enumerable
            .Range(0, 4)
            .Select(index => (ReportingCoveragePeriod.Week, today.AddDays(-7 * index)))
            .Concat(
                Enumerable
                    .Range(0, 3)
                    .Select(index => (ReportingCoveragePeriod.Month, today.AddMonths(-index)))
            )
            .Concat(
                (settings.DeadlineRevisions ?? [])
                    .SelectMany(revision => revision.Rules.Overrides ?? [])
                    .Where(item => item.PeriodStart <= today)
                    .Select(item => (item.Period, item.PeriodStart))
            )
            .Select(cycle =>
                (Kind: cycle.Item1, Range: ReportingDateRange.For(cycle.Item1, cycle.Item2))
            )
            .Distinct();

        foreach (var cycle in cycles)
        {
            var rules = settings.DeadlinesFor(cycle.Kind, cycle.Range);
            var deadline = ReportingDeadlineSchedule.For(rules, cycle.Kind, cycle.Range, calendar);
            if (deadline is null || deadline.DueAt < now.AddDays(-7))
                continue;

            var reminderAt = deadline.DueAt.AddHours(-(rules.ReminderLeadHours ?? 24));
            if (now < reminderAt)
                continue;

            var checkpoint = new CoveragePeriod(
                cycle.Kind,
                cycle.Range,
                calendar,
                settings,
                today,
                now,
                deadline
            );
            var measured = (
                await MeasureCoverageAsync([person], checkpoint, cancellationToken)
            ).Single();
            if (measured.Closing is not null || measured.Coverage.UnreportedHours <= 0)
                continue;

            // The reminder becomes the person's work at its reminder time, or later when the rules
            // governing the period were saved or their account was linked after it.
            linkedAt ??= await personnel.FindAccountLinkedAtAsync(
                person.Id,
                UserId,
                cancellationToken
            );
            var rulesSavedAt = settings.DeadlineRevisionFor(cycle.Kind, cycle.Range)?.RecordedAt;
            var actionableAt = new[]
            {
                reminderAt,
                rulesSavedAt ?? DateTimeOffset.MinValue,
                linkedAt ?? DateTimeOffset.MinValue,
            }.Max();

            var month = ReportingMonth
                .Containing(cycle.Range.EndsOn)
                .FirstDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            notices.Add(
                new WorkflowNotice(
                    new(
                        cycle.Kind == ReportingCoveragePeriod.Week
                            ? TimeReportingNoticeKinds.WeeklyDeadline
                            : TimeReportingNoticeKinds.MonthlyDeadline,
                        ReportingEntryIdentity.For(person.Id, cycle.Range.StartsOn.DayNumber),
                        deadline.DueAt.UtcTicks
                    ),
                    actionableAt,
                    WorkflowNoticePortal.Employee,
                    $"/time-reporting?month={month}",
                    null,
                    deadline.DueAt
                )
            );
        }
    }

    private async Task AddMonthClosureNoticesAsync(
        List<WorkflowNotice> notices,
        PersonnelDirectoryEntry person,
        DateTimeOffset decisionWindow,
        CancellationToken cancellationToken
    )
    {
        var closed = await db
            .MonthClosures.AsNoTracking()
            .Where(row => row.PersonId == person.Id && row.ClosedAt >= decisionWindow)
            .Select(row => new { row.ClosedAt, row.MonthStart })
            .ToArrayAsync(cancellationToken);
        foreach (var row in closed)
        {
            var month = row.MonthStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            notices.Add(
                new WorkflowNotice(
                    new(
                        TimeReportingNoticeKinds.MonthClosed,
                        ReportingEntryIdentity.For(person.Id, row.MonthStart.DayNumber)
                    ),
                    row.ClosedAt,
                    WorkflowNoticePortal.Employee,
                    $"/time-reporting?month={month}",
                    month
                )
            );
        }
    }
}
