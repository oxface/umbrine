namespace Umbrine.Access.Contracts;

public sealed record CalendarHoliday(DateOnly Date, string? Name, DateOnly? ObservedOn);

public sealed record WorkingCalendar(
    string TimeZoneId,
    IReadOnlyList<DayOfWeek> WorkingDays,
    IReadOnlyList<CalendarHoliday> Holidays,
    long Version
);

public sealed record SaveWorkingCalendar(
    string TimeZoneId,
    DayOfWeek[] WorkingDays,
    CalendarHoliday[] Holidays,
    long ExpectedVersion
);
