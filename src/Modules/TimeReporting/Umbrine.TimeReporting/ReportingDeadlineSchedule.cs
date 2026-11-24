using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal static class ReportingDeadlineSchedule
{
    internal static void Validate(ReportingDeadlines? deadlines)
    {
        if (
            deadlines?.Weekly is { } weekly
                && (!Enum.IsDefined(weekly.Day) || !IsWholeMinute(weekly.LocalTime))
            || deadlines?.MonthEnd is { } monthly
                && (monthly.DaysBeforeEnd is < 0 or > 27 || !IsWholeMinute(monthly.LocalTime))
        )
            throw new TimeReportingValidationException("time-reporting.settings.deadlines-invalid");
    }

    internal static ReportingDeadline? For(
        ReportingDeadlines? deadlines,
        ReportingCoveragePeriod period,
        ReportingDateRange range,
        string timeZoneId
    )
    {
        var scheduled = period switch
        {
            ReportingCoveragePeriod.Week when deadlines?.Weekly is { } weekly => (
                DayNumber: range.StartsOn.DayNumber + ((int)weekly.Day + 6) % 7,
                weekly.LocalTime
            ),
            ReportingCoveragePeriod.Month when deadlines?.MonthEnd is { } monthly => (
                DayNumber: range.EndsOn.DayNumber - monthly.DaysBeforeEnd,
                monthly.LocalTime
            ),
            _ => ((int DayNumber, TimeOnly LocalTime)?)null,
        };
        if (scheduled is not { } cutoff || cutoff.DayNumber > range.EndsOn.DayNumber)
            return null;

        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var local = DateOnly.FromDayNumber(cutoff.DayNumber).ToDateTime(cutoff.LocalTime);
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

        return new(new DateTimeOffset(ticks, TimeSpan.Zero), timeZoneId);
    }

    internal static DateOnly SicknessHorizon(
        ReportingDeadlines? deadlines,
        DateOnly today,
        DateTimeOffset now,
        string timeZoneId
    )
    {
        if (deadlines is null)
            return today;

        var horizon = today;
        foreach (
            var period in new[] { ReportingCoveragePeriod.Week, ReportingCoveragePeriod.Month }
        )
        {
            var range = ReportingDateRange.For(period, today);
            if (
                For(deadlines, period, range, timeZoneId) is { } cutoff
                && now >= cutoff.DueAt
                && range.EndsOn > horizon
            )
                horizon = range.EndsOn;
        }

        return horizon;
    }

    private static bool IsWholeMinute(TimeOnly time) => time.Ticks % TimeSpan.TicksPerMinute == 0;
}
