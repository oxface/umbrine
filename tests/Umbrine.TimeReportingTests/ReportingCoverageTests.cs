using Umbrine.Access.Contracts;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReportingTests;

public sealed class ReportingCoverageTests
{
    private static readonly DayOfWeek[] Weekdays =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
    ];

    [Fact]
    public void Coverage_FractionalWeeklyTarget_PreservesTotalAndFloorsRemaining()
    {
        var monday = new DateOnly(2026, 9, 28);
        var range = ReportingDateRange.For(ReportingCoveragePeriod.Week, monday);
        var hours = new CalendarWorkingHours(new WorkingCalendar("UTC", Weekdays, [], 0), 32.01m);

        var coverage = ReportingCoverageCalculator.Measure(range, hours, 36, 3, [], false);

        Assert.Equal(32.01m, coverage.ExpectedHours);
        Assert.Equal(36, coverage.SubmittedWorkHours);
        Assert.Equal(3, coverage.SubmittedProvisionalHours);
        Assert.Equal(0, coverage.UnreportedHours);
    }

    [Fact]
    public void Coverage_ObservedHoliday_SkipsTheWorkingDayAcrossAMonthBoundary()
    {
        var monday = new DateOnly(2026, 9, 28);
        var range = ReportingDateRange.For(ReportingCoveragePeriod.Week, monday.AddDays(3));
        var calendar = new WorkingCalendar(
            "UTC",
            Weekdays,
            [new(monday.AddDays(-1), "Weekend holiday", monday)],
            0
        );

        var coverage = ReportingCoverageCalculator.Measure(
            range,
            new(calendar, 20),
            6,
            0,
            [],
            false
        );

        Assert.Equal(monday, range.StartsOn);
        Assert.Equal(monday.AddDays(6), range.EndsOn);
        Assert.Equal(16, coverage.ExpectedHours);
        Assert.Equal(10, coverage.UnreportedHours);
    }

    [Fact]
    public void ReportingDateRange_ExtremeCalendarWeeks_StayWithinSupportedDates()
    {
        var first = ReportingDateRange.For(ReportingCoveragePeriod.Week, DateOnly.MinValue);
        var last = ReportingDateRange.For(ReportingCoveragePeriod.Week, DateOnly.MaxValue);

        Assert.Equal(DateOnly.MinValue, first.StartsOn);
        Assert.Equal(new DateOnly(1, 1, 7), first.EndsOn);
        Assert.Equal(new DateOnly(9999, 12, 27), last.StartsOn);
        Assert.Equal(DateOnly.MaxValue, last.EndsOn);
    }
}
