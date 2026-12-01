using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Checklists;

internal sealed class ChecklistDueDates(
    WorkingCalendar calendar,
    PersonnelLocationTimeline? location
)
{
    private readonly HashSet<DateOnly> daysOff = calendar
        .ResolveHolidays(location is null ? null : location.LocationOn)
        .Select(item => item.Date)
        .ToHashSet();

    internal DateOnly Offset(DateOnly anchorOn, int workingDays)
    {
        var date = anchorOn;
        var direction = Math.Sign(workingDays);
        while (workingDays != 0)
        {
            var day = date.DayNumber + direction;
            if (day < DateOnly.MinValue.DayNumber || day > DateOnly.MaxValue.DayNumber)
                throw new PersonnelValidationException("personnel.checklist.deadline-invalid");

            date = DateOnly.FromDayNumber(day);
            if (calendar.WorkingDays.Contains(date.DayOfWeek) && !daysOff.Contains(date))
                workingDays -= direction;
        }

        return date;
    }
}
