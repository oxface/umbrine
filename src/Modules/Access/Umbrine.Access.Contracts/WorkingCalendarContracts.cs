namespace Umbrine.Access.Contracts;

public sealed record WorkingCalendar(
    string TimeZoneId,
    IReadOnlyList<DayOfWeek> WorkingDays,
    IReadOnlyList<DateOnly> Holidays,
    long Version
);

public sealed record SaveWorkingCalendar(
    string TimeZoneId,
    DayOfWeek[] WorkingDays,
    DateOnly[] Holidays,
    long ExpectedVersion
);
