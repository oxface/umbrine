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
    ) => ResolveHolidays(DateOnly.MinValue, DateOnly.MaxValue).For(locationOn);

    /// <summary>
    /// Resolves the holidays inside an inclusive period once. Callers that evaluate several people
    /// for the same period reuse the result instead of reprocessing the stored calendar per person.
    /// </summary>
    public ResolvedCalendarHolidays ResolveHolidays(DateOnly startsOn, DateOnly endsOn) =>
        new(this, startsOn, endsOn);
}

/// <summary>
/// Effective shared and location holidays of one calendar inside an inclusive period. Shared
/// holidays win when a location marks the same day. Lookups outside the period are refused rather
/// than reported as ordinary days.
/// </summary>
public sealed class ResolvedCalendarHolidays
{
    private readonly Dictionary<DateOnly, EffectiveCalendarHoliday> shared = [];
    private readonly Dictionary<(Guid LocationId, DateOnly Date), EffectiveCalendarHoliday> local =
    [];

    internal ResolvedCalendarHolidays(WorkingCalendar calendar, DateOnly startsOn, DateOnly endsOn)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(endsOn, startsOn);

        StartsOn = startsOn;
        EndsOn = endsOn;
        foreach (var holiday in calendar.Holidays)
            Add(holiday);

        foreach (var holiday in calendar.LocationHolidays ?? [])
            Add(holiday);
    }

    public DateOnly StartsOn { get; }
    public DateOnly EndsOn { get; }

    /// <summary>Finds the effective holiday on a date for a person with the given dated location.</summary>
    public EffectiveCalendarHoliday? Find(DateOnly date, Func<DateOnly, Guid?>? locationOn = null)
    {
        if (date < StartsOn || date > EndsOn)
            throw new ArgumentOutOfRangeException(
                nameof(date),
                date,
                "The date is outside the resolved holiday period."
            );

        if (shared.TryGetValue(date, out var holiday))
            return holiday;

        return
            local.Count > 0
            && locationOn?.Invoke(date) is { } locationId
            && local.TryGetValue((locationId, date), out holiday)
            ? holiday
            : null;
    }

    /// <summary>Lists the period's effective holidays for a person with the given dated location.</summary>
    public IReadOnlyList<EffectiveCalendarHoliday> For(Func<DateOnly, Guid?>? locationOn = null)
    {
        var holidays = shared.Values.ToList();
        if (locationOn is not null)
            holidays.AddRange(
                local
                    .Where(item =>
                        !shared.ContainsKey(item.Key.Date)
                        && locationOn(item.Key.Date) == item.Key.LocationId
                    )
                    .Select(item => item.Value)
            );

        return holidays.OrderBy(holiday => holiday.Date).ToArray();
    }

    private void Add(CalendarHoliday holiday)
    {
        Add(holiday.LocationId, new(holiday.Date, holiday.Name, null));
        if (holiday.ObservedOn is { } observed)
            Add(holiday.LocationId, new(observed, holiday.Name, holiday.Date));
    }

    private void Add(Guid? locationId, EffectiveCalendarHoliday holiday)
    {
        if (holiday.Date < StartsOn || holiday.Date > EndsOn)
            return;

        if (locationId is { } id)
            local.TryAdd((id, holiday.Date), holiday);
        else
            shared.TryAdd(holiday.Date, holiday);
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
