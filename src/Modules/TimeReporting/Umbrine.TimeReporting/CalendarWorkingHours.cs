using Umbrine.Access.Contracts;

namespace Umbrine.TimeReporting;

internal sealed class CalendarWorkingHours
{
    private readonly HashSet<DateOnly> holidays;
    private readonly Dictionary<DayOfWeek, decimal> dailyHours;

    internal CalendarWorkingHours(WorkingCalendar calendar, decimal weeklyHours)
    {
        holidays = calendar
            .Holidays.Select(holiday => holiday.Date)
            .Concat(calendar.Holidays.Select(holiday => holiday.ObservedOn).OfType<DateOnly>())
            .ToHashSet();
        var days = calendar.WorkingDays.OrderBy(day => ((int)day + 6) % 7).ToArray();

        // Round cumulative shares so a full holiday-free week accounts for exactly the target.
        dailyHours = days.Select(
                (day, index) =>
                    new
                    {
                        Day = day,
                        Hours = decimal.Round(weeklyHours * (index + 1) / days.Length, 2)
                            - decimal.Round(weeklyHours * index / days.Length, 2),
                    }
            )
            .ToDictionary(day => day.Day, day => day.Hours);
    }

    internal decimal In(ReportingDateRange range)
    {
        decimal total = 0;
        for (var day = range.StartsOn.DayNumber; day <= range.EndsOn.DayNumber; day++)
            total += On(DateOnly.FromDayNumber(day));

        return total;
    }

    internal bool IsWorkingDay(DateOnly date) =>
        dailyHours.ContainsKey(date.DayOfWeek) && !holidays.Contains(date);

    internal decimal On(DateOnly date) => IsWorkingDay(date) ? dailyHours[date.DayOfWeek] : 0;
}
