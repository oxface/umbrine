using Umbrine.Access.Contracts;

namespace Umbrine.Access.Organizations;

internal sealed class WorkingCalendarSettings
{
    private WorkingCalendarSettings(
        string timeZoneId,
        DayOfWeek[] workingDays,
        CalendarHoliday[] holidays
    )
    {
        TimeZoneId = timeZoneId;
        WorkingDays = Array.AsReadOnly(workingDays);
        Holidays = Array.AsReadOnly(holidays);
    }

    internal string TimeZoneId { get; }
    internal IReadOnlyList<DayOfWeek> WorkingDays { get; }
    internal IReadOnlyList<CalendarHoliday> Holidays { get; }

    internal static WorkingCalendarSettings Create(
        string? timeZoneId,
        DayOfWeek[]? workingDays,
        CalendarHoliday[]? holidays
    )
    {
        var timeZone = timeZoneId?.Trim();
        if (
            string.IsNullOrEmpty(timeZone)
            || timeZone.Length > 100
            || (timeZone != "UTC" && !TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZone, out _))
            || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _)
        )
            throw new AccessValidationException("organization.working-calendar.time-zone-invalid");

        if (
            workingDays is not { Length: >= 1 and <= 7 }
            || workingDays.Any(day => !Enum.IsDefined(day))
            || workingDays.Distinct().Count() != workingDays.Length
        )
            throw new AccessValidationException(
                "organization.working-calendar.working-days-invalid"
            );

        if (holidays is null || holidays.Any(holiday => holiday is null))
            throw new AccessValidationException("organization.working-calendar.holidays-invalid");

        var occupied = holidays.Select(holiday => (holiday.LocationId, holiday.Date)).ToHashSet();
        if (occupied.Count != holidays.Length)
            throw new AccessValidationException("organization.working-calendar.holidays-invalid");

        var normalized = new List<CalendarHoliday>(holidays.Length);
        foreach (var holiday in holidays)
        {
            var name = holiday.Name?.Trim();
            if (name is { Length: > 200 })
                throw new AccessValidationException(
                    "organization.working-calendar.holiday-name-invalid"
                );

            if (
                holiday.ObservedOn is { } observed
                && (
                    workingDays.Contains(holiday.Date.DayOfWeek)
                    || observed <= holiday.Date
                    || !workingDays.Contains(observed.DayOfWeek)
                    || !occupied.Add((holiday.LocationId, observed))
                )
            )
                throw new AccessValidationException(
                    "organization.working-calendar.observed-date-invalid"
                );

            normalized.Add(holiday with { Name = string.IsNullOrEmpty(name) ? null : name });
        }

        return new(
            timeZone,
            workingDays.Order().ToArray(),
            normalized
                .OrderBy(holiday => holiday.LocationId)
                .ThenBy(holiday => holiday.Date)
                .ToArray()
        );
    }
}
