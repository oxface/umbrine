using Umbrine.Access.Contracts;
using Umbrine.Access.Organizations;

namespace Umbrine.Access.Persistence;

internal sealed class OrganizationRow
{
    public Guid Id { get; init; }
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public string TimeZoneId { get; private set; } = "UTC";
    private int[] WorkingDayNumbers { get; set; } = [1, 2, 3, 4, 5];
    private CalendarHoliday[] Holidays { get; set; } = [];
    public long Version { get; set; } = 1;

    internal IEnumerable<DayOfWeek> GetWorkingDays() =>
        WorkingDayNumbers.Select(day => (DayOfWeek)day);

    internal IReadOnlyList<CalendarHoliday> GetHolidays() => Array.AsReadOnly(Holidays);

    internal bool ChangeWorkingCalendar(
        string? timeZoneId,
        DayOfWeek[]? workingDays,
        CalendarHoliday[]? holidays,
        long expectedVersion
    )
    {
        if (Version != expectedVersion)
            throw new AccessConflictException();

        var settings = WorkingCalendarSettings.Create(timeZoneId, workingDays, holidays);
        var dayNumbers = settings.WorkingDays.Select(day => (int)day).ToArray();
        if (
            TimeZoneId == settings.TimeZoneId
            && WorkingDayNumbers.SequenceEqual(dayNumbers)
            && Holidays.SequenceEqual(settings.Holidays)
        )
            return false;

        TimeZoneId = settings.TimeZoneId;
        WorkingDayNumbers = dayNumbers;
        Holidays = settings.Holidays.ToArray();
        Version++;
        return true;
    }
}
