using Umbrine.Access.Contracts;

namespace Umbrine.Access.Organizations;

internal static class WorkingCalendarBudget
{
    /// <summary>
    /// Refuses a calendar whose holiday lists exceed the host's budget. Run it before validating
    /// individual holidays or locations so oversized changes cost only a count.
    /// </summary>
    internal static void Require(
        WorkingCalendarLimits limits,
        IReadOnlyCollection<CalendarHoliday?> shared,
        IReadOnlyCollection<CalendarHoliday?> locations
    )
    {
        if (shared.Count + locations.Count > limits.HolidaysPerOrganization)
            throw new AccessValidationException("organization.working-calendar.holiday-limit");

        if (
            shared.Count > limits.HolidaysPerList
            || locations
                .CountBy(holiday => holiday?.LocationId ?? Guid.Empty)
                .Any(list => list.Value > limits.HolidaysPerList)
        )
            throw new AccessValidationException("organization.working-calendar.list-holiday-limit");
    }
}
