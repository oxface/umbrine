namespace Umbrine.Access.Contracts;

public sealed record CalendarHoliday(
    DateOnly Date,
    string? Name,
    DateOnly? ObservedOn,
    Guid? LocationId = null
);

public sealed record WorkingCalendar(
    string TimeZoneId,
    IReadOnlyList<DayOfWeek> WorkingDays,
    IReadOnlyList<CalendarHoliday> Holidays,
    long Version,
    IReadOnlyList<CalendarHoliday>? LocationHolidays = null
)
{
    /// <summary>Resolves shared and local holidays by their actual and observed dates.</summary>
    public IReadOnlyList<EffectiveCalendarHoliday> ResolveHolidays(
        Func<DateOnly, Guid?>? locationOn = null
    )
    {
        var days = new Dictionary<DateOnly, EffectiveCalendarHoliday>();
        foreach (var holiday in Holidays)
            Add(holiday);

        if (locationOn is not null && LocationHolidays is not null)
            foreach (var holiday in LocationHolidays)
                Add(holiday);

        return days.Values.OrderBy(day => day.Date).ToArray();

        void Add(CalendarHoliday holiday)
        {
            if (
                holiday.LocationId is null
                || holiday.LocationId == locationOn?.Invoke(holiday.Date)
            )
                days.TryAdd(holiday.Date, new(holiday.Date, holiday.Name, null));

            if (
                holiday.ObservedOn is { } observed
                && (
                    holiday.LocationId is null || holiday.LocationId == locationOn?.Invoke(observed)
                )
            )
                days.TryAdd(observed, new(observed, holiday.Name, holiday.Date));
        }
    }
}

public sealed record EffectiveCalendarHoliday(DateOnly Date, string? Name, DateOnly? Observes);

public sealed record SaveWorkingCalendar(
    string TimeZoneId,
    DayOfWeek[] WorkingDays,
    CalendarHoliday[] Holidays,
    long ExpectedVersion,
    CalendarHoliday[]? LocationHolidays = null
);
