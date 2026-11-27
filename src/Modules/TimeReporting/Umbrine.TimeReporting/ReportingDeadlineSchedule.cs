using Umbrine.Access.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal static class ReportingDeadlineSchedule
{
    internal static void Validate(ReportingDeadlines? deadlines)
    {
        if (
            deadlines?.ReminderLeadHours is < 0 or > 168
            || deadlines?.Weekly is { } weekly
                && (
                    !Enum.IsDefined(weekly.Day)
                    || !Enum.IsDefined(weekly.Rollover)
                    || !IsWholeMinute(weekly.LocalTime)
                )
            || deadlines?.MonthEnd is { } monthly
                && (
                    monthly.DaysBeforeEnd is < -27 or > 27
                    || !Enum.IsDefined(monthly.Rollover)
                    || !IsWholeMinute(monthly.LocalTime)
                )
        )
            throw InvalidDeadline();

        if (deadlines?.Overrides is not { } overrides)
            return;

        var periods = new HashSet<(ReportingCoveragePeriod, DateOnly)>();
        foreach (var exception in overrides)
        {
            if (
                exception is null
                || !Enum.IsDefined(exception.Period)
                || ReportingDateRange.For(exception.Period, exception.PeriodStart).StartsOn
                    != exception.PeriodStart
                || !IsWholeMinute(exception.LocalTime)
                || !periods.Add((exception.Period, exception.PeriodStart))
            )
                throw InvalidDeadline();
        }
    }

    internal static ReportingDeadline? For(
        ReportingDeadlines? deadlines,
        ReportingCoveragePeriod period,
        ReportingDateRange range,
        WorkingCalendar calendar
    )
    {
        var exception = deadlines?.Overrides?.FirstOrDefault(item =>
            item.Period == period && item.PeriodStart == range.StartsOn
        );
        var scheduled = exception is not null
            ? (exception.DueOn, exception.LocalTime)
            : RecurringDueDate(deadlines, period, range, calendar);
        if (scheduled is not { } cutoff)
            return null;

        var zone = TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZoneId);
        var local = cutoff.DueOn.ToDateTime(cutoff.LocalTime);
        // Shift through a clock gap. Give the full local hour when the clock repeats.
        while (zone.IsInvalidTime(local))
            local = local.AddMinutes(1);

        var offset = zone.IsAmbiguousTime(local)
            ? zone.GetAmbiguousTimeOffsets(local).Min()
            : zone.GetUtcOffset(local);
        var ticks = Math.Clamp(
            local.Ticks - offset.Ticks,
            DateTime.MinValue.Ticks,
            DateTime.MaxValue.Ticks
        );

        return new(new DateTimeOffset(ticks, TimeSpan.Zero), calendar.TimeZoneId);
    }

    internal static DateOnly SicknessHorizon(
        Func<ReportingCoveragePeriod, ReportingDateRange, ReportingDeadlines> deadlines,
        DateOnly today,
        DateTimeOffset now,
        WorkingCalendar calendar
    )
    {
        var horizon = today;
        foreach (
            var period in new[] { ReportingCoveragePeriod.Week, ReportingCoveragePeriod.Month }
        )
        {
            var range = ReportingDateRange.For(period, today);
            if (
                range.EndsOn > horizon
                && For(deadlines(period, range), period, range, calendar) is { } cutoff
                && now >= cutoff.DueAt
            )
                horizon = range.EndsOn;
        }

        return horizon;
    }

    private static (DateOnly DueOn, TimeOnly LocalTime)? RecurringDueDate(
        ReportingDeadlines? deadlines,
        ReportingCoveragePeriod period,
        ReportingDateRange range,
        WorkingCalendar calendar
    )
    {
        if (period == ReportingCoveragePeriod.Week && deadlines?.Weekly is { } weekly)
        {
            var days = ((int)weekly.Day + 6) % 7 + (weekly.FollowingWeek ? 7 : 0);
            var date = AddDays(range.StartsOn, days);
            var due = date is { } day ? Roll(day, weekly.Rollover, calendar) : null;
            return due is { } dueOn ? (dueOn, weekly.LocalTime) : null;
        }

        if (period == ReportingCoveragePeriod.Month && deadlines?.MonthEnd is { } monthly)
        {
            var days = -monthly.DaysBeforeEnd;
            var date = monthly.WorkingDays
                ? AddWorkingDays(range.EndsOn, days, new CalendarWorkingHours(calendar, 0))
                : AddDays(range.EndsOn, days);
            var due = date is { } day ? Roll(day, monthly.Rollover, calendar) : null;
            return due is { } dueOn ? (dueOn, monthly.LocalTime) : null;
        }

        return null;
    }

    private static DateOnly? Roll(
        DateOnly date,
        ReportingDeadlineRollover rollover,
        WorkingCalendar calendar
    )
    {
        if (rollover == ReportingDeadlineRollover.KeepDate)
            return date;

        var workingHours = new CalendarWorkingHours(calendar, 0);
        if (workingHours.IsWorkingDay(date))
            return date;

        return AddWorkingDays(
            date,
            rollover == ReportingDeadlineRollover.NextWorkingDay ? 1 : -1,
            workingHours
        );
    }

    private static DateOnly? AddWorkingDays(
        DateOnly date,
        int days,
        CalendarWorkingHours workingHours
    )
    {
        var direction = Math.Sign(days);
        while (days != 0)
        {
            if (AddDays(date, direction) is not { } next)
                return null;

            date = next;
            if (workingHours.IsWorkingDay(date))
                days -= direction;
        }

        return date;
    }

    private static DateOnly? AddDays(DateOnly date, int days)
    {
        var day = date.DayNumber + days;
        return day >= DateOnly.MinValue.DayNumber && day <= DateOnly.MaxValue.DayNumber
            ? DateOnly.FromDayNumber(day)
            : null;
    }

    private static bool IsWholeMinute(TimeOnly time) => time.Ticks % TimeSpan.TicksPerMinute == 0;

    private static TimeReportingValidationException InvalidDeadline() =>
        new("time-reporting.settings.deadlines-invalid");
}
