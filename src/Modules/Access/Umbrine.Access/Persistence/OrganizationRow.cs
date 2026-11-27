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
    public bool IsDemo { get; init; }
    public bool ExpertPublishingEnabled { get; private set; } = true;

    internal void SeedDemoCalendar(int year)
    {
        Holidays =
        [
            new(new DateOnly(year, 4, 15), "Sample company holiday", null),
            new(new DateOnly(year, 9, 15), "Sample office closure", null),
        ];
    }

    internal bool ChangeExpertPublishing(ChangeExpertPublishingSetting change)
    {
        if (Version != change.ExpectedVersion)
            throw new AccessConflictException();

        if (ExpertPublishingEnabled == change.Enabled)
            return false;

        ExpertPublishingEnabled = change.Enabled;
        Version++;
        return true;
    }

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
