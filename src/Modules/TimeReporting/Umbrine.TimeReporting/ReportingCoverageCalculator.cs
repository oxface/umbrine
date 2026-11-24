using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal static class ReportingCoverageCalculator
{
    internal static ReportingCoverage Measure(
        ReportingDateRange range,
        CalendarWorkingHours calendar,
        decimal submittedWork,
        decimal submittedProvisional,
        IEnumerable<TimeEntry> absences,
        bool hasUnmappedAbsence
    )
    {
        decimal expected = 0;
        for (var day = range.StartsOn.DayNumber; day <= range.EndsOn.DayNumber; day++)
            expected += calendar.On(DateOnly.FromDayNumber(day));

        decimal acceptedAbsence = 0;
        decimal pendingLeave = 0;
        foreach (var absence in absences)
        {
            if (absence.Status == WorkEntryStatus.SourceAccepted)
                acceptedAbsence += absence.Hours;
            if (absence.Status == WorkEntryStatus.LeavePending)
                pendingLeave += absence.Hours;
        }

        return new(
            expected,
            submittedWork,
            submittedProvisional,
            acceptedAbsence,
            pendingLeave,
            Math.Max(0, expected - submittedWork - acceptedAbsence),
            hasUnmappedAbsence
        );
    }
}
