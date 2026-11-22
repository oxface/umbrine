using Umbrine.Access.Contracts;

namespace Umbrine.Access.Organizations;

internal sealed class WorkingCalendarSettings
{
    private WorkingCalendarSettings(string timeZoneId, DayOfWeek[] workingDays, DateOnly[] holidays)
    {
        TimeZoneId = timeZoneId;
        WorkingDays = Array.AsReadOnly(workingDays);
        Holidays = Array.AsReadOnly(holidays);
    }

    internal string TimeZoneId { get; }
    internal IReadOnlyList<DayOfWeek> WorkingDays { get; }
    internal IReadOnlyList<DateOnly> Holidays { get; }

    internal static WorkingCalendarSettings Create(
        string? timeZoneId,
        DayOfWeek[]? workingDays,
        DateOnly[]? holidays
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

        if (holidays is null || holidays.Distinct().Count() != holidays.Length)
            throw new AccessValidationException("organization.working-calendar.holidays-invalid");

        return new(timeZone, workingDays.Order().ToArray(), holidays.Order().ToArray());
    }
}
