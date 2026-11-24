using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record ReportingDateRange(DateOnly StartsOn, DateOnly EndsOn)
{
    internal static ReportingDateRange For(ReportingCoveragePeriod period, DateOnly date) =>
        period switch
        {
            ReportingCoveragePeriod.Month => new(
                new DateOnly(date.Year, date.Month, 1),
                new DateOnly(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month))
            ),
            ReportingCoveragePeriod.Week => WeekContaining(date),
            _ => throw new TimeReportingValidationException(
                "time-reporting.coverage.period-invalid"
            ),
        };

    private static ReportingDateRange WeekContaining(DateOnly date)
    {
        var monday = date.DayNumber - ((int)date.DayOfWeek + 6) % 7;

        return new(
            DateOnly.FromDayNumber(Math.Max(DateOnly.MinValue.DayNumber, monday)),
            DateOnly.FromDayNumber(Math.Min(DateOnly.MaxValue.DayNumber, monday + 6))
        );
    }
}
