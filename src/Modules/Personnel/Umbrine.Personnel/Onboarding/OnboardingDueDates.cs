using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Onboarding;

internal sealed class OnboardingDueDates(WorkingCalendar calendar)
{
    private readonly HashSet<DateOnly> daysOff = calendar
        .Holidays.Select(item => item.Date)
        .Concat(calendar.Holidays.Select(item => item.ObservedOn).OfType<DateOnly>())
        .ToHashSet();

    internal DateOnly Offset(DateOnly joiningOn, int workingDays)
    {
        var date = joiningOn;
        var direction = Math.Sign(workingDays);
        while (workingDays != 0)
        {
            var day = date.DayNumber + direction;
            if (day < DateOnly.MinValue.DayNumber || day > DateOnly.MaxValue.DayNumber)
                throw new PersonnelValidationException("personnel.onboarding.deadline-invalid");

            date = DateOnly.FromDayNumber(day);
            if (calendar.WorkingDays.Contains(date.DayOfWeek) && !daysOff.Contains(date))
                workingDays -= direction;
        }

        return date;
    }
}
