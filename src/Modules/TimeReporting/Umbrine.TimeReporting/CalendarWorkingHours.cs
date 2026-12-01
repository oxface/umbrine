using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.TimeReporting;

internal sealed class CalendarWorkingHours
{
    private readonly HashSet<DateOnly> holidays;
    private readonly Dictionary<DayOfWeek, decimal> dailyHours;
    private readonly IReadOnlyList<PersonnelEmploymentDates> employment;

    internal CalendarWorkingHours(
        WorkingCalendar calendar,
        decimal weeklyHours,
        PersonnelLocationTimeline? location = null,
        IReadOnlyList<PersonnelEmploymentDates>? employment = null
    )
    {
        this.employment = employment ?? [];
        holidays = calendar
            .ResolveHolidays(location is null ? null : location.LocationOn)
            .Select(holiday => holiday.Date)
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
        dailyHours.ContainsKey(date.DayOfWeek)
        && !holidays.Contains(date)
        && (
            employment.Count == 0
            || employment.Any(period =>
                period.StartOn <= date && (period.EndOn == null || date <= period.EndOn)
            )
        );

    internal decimal On(DateOnly date) => IsWorkingDay(date) ? dailyHours[date.DayOfWeek] : 0;
}
