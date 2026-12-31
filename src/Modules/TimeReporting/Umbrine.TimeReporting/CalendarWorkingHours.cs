using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.TimeReporting;

internal sealed class CalendarWorkingHours
{
    private readonly ResolvedCalendarHolidays holidays;
    private readonly Func<DateOnly, Guid?>? locationOn;
    private readonly Dictionary<DayOfWeek, decimal> dailyHours;
    private readonly IReadOnlyList<PersonnelEmploymentDates> employment;

    /// <summary>Applies the shared holidays on every date, as organization-wide schedules do.</summary>
    internal CalendarWorkingHours(WorkingCalendar calendar, decimal weeklyHours)
        : this(
            calendar.WorkingDays,
            (calendar with { LocationHolidays = null }).ResolveHolidays(
                DateOnly.MinValue,
                DateOnly.MaxValue
            ),
            weeklyHours,
            null,
            []
        ) { }

    private CalendarWorkingHours(
        IReadOnlyList<DayOfWeek> workingDays,
        ResolvedCalendarHolidays holidays,
        decimal weeklyHours,
        PersonnelLocationTimeline? location,
        IReadOnlyList<PersonnelEmploymentDates> employment
    )
    {
        this.holidays = holidays;
        locationOn = location is null ? null : location.LocationOn;
        this.employment = employment;
        var days = workingDays.OrderBy(day => ((int)day + 6) % 7).ToArray();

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

    /// <summary>
    /// Resolves the calendar's holidays for the reporting period once and shares the result across
    /// the selected people; each person still applies the location effective on every date.
    /// </summary>
    internal static Dictionary<Guid, CalendarWorkingHours> ForPeople(
        WorkingCalendar calendar,
        ReportingDateRange range,
        ReportingPolicy policy,
        IReadOnlyCollection<Guid> personIds,
        IReadOnlyDictionary<Guid, PersonnelLocationTimeline>? locations,
        ILookup<Guid, PersonnelEmploymentDates> employment
    )
    {
        var holidays = calendar.ResolveHolidays(range.StartsOn, range.EndsOn);

        return personIds.ToDictionary(
            id => id,
            id => new CalendarWorkingHours(
                calendar.WorkingDays,
                holidays,
                policy.WeeklyHoursFor(id),
                locations?.GetValueOrDefault(id),
                employment[id].ToArray()
            )
        );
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
        && holidays.Find(date, locationOn) is null
        && (
            employment.Count == 0
            || employment.Any(period =>
                period.StartOn <= date && (period.EndOn == null || date <= period.EndOn)
            )
        );

    internal decimal On(DateOnly date) => IsWorkingDay(date) ? dailyHours[date.DayOfWeek] : 0;
}
