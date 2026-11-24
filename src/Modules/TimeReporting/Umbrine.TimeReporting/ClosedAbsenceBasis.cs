using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record ClosedAbsenceBasis(
    decimal[] DailyHours,
    Dictionary<AbsenceReportingCategory, WorkAttribution> Destinations
)
{
    internal static ClosedAbsenceBasis Capture(
        DateOnly month,
        CalendarWorkingHours capacity,
        Dictionary<AbsenceReportingCategory, WorkAttribution> destinations
    ) =>
        new(
            Enumerable
                .Range(0, DateTime.DaysInMonth(month.Year, month.Month))
                .Select(offset => capacity.On(month.AddDays(offset)))
                .ToArray(),
            destinations
        );

    internal decimal HoursOn(DateOnly date) => DailyHours[date.Day - 1];
}
