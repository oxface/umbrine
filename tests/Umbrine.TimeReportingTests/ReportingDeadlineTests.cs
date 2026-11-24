using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReportingTests;

public sealed class ReportingDeadlineTests
{
    [Fact]
    public void ReportingDeadlines_InvalidDaysAndSubminuteCutoffs_RejectsSettings()
    {
        Assert.Throws<TimeReportingValidationException>(() =>
            ReportingDeadlineSchedule.Validate(new(new((DayOfWeek)7, new(12, 0)), null))
        );
        Assert.Throws<TimeReportingValidationException>(() =>
            ReportingDeadlineSchedule.Validate(new(new(DayOfWeek.Friday, new(12, 0, 1)), null))
        );
        Assert.Throws<TimeReportingValidationException>(() =>
            ReportingDeadlineSchedule.Validate(new(null, new(-1, new(12, 0))))
        );
        Assert.Throws<TimeReportingValidationException>(() =>
            ReportingDeadlineSchedule.Validate(new(null, new(28, new(12, 0))))
        );
        ReportingDeadlineSchedule.Validate(new(null, new(27, new(0, 0))));
    }

    [Fact]
    public void WeeklyDeadline_AcrossDaylightSaving_UsesNextValidOrLaterLocalTime()
    {
        var rules = new ReportingDeadlines(new(DayOfWeek.Sunday, new(2, 30)), null);
        var spring = ReportingDateRange.For(ReportingCoveragePeriod.Week, new(2026, 3, 8));
        var fall = ReportingDateRange.For(ReportingCoveragePeriod.Week, new(2026, 11, 1));

        var skipped = ReportingDeadlineSchedule.For(
            rules,
            ReportingCoveragePeriod.Week,
            spring,
            "America/New_York"
        );
        var repeated = ReportingDeadlineSchedule.For(
            rules with
            {
                Weekly = new(DayOfWeek.Sunday, new(1, 30)),
            },
            ReportingCoveragePeriod.Week,
            fall,
            "America/New_York"
        );

        Assert.Equal(new DateTimeOffset(2026, 3, 8, 7, 0, 0, TimeSpan.Zero), skipped!.DueAt);
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 6, 30, 0, TimeSpan.Zero), repeated!.DueAt);
    }

    [Fact]
    public void ReportingDeadlines_AsCutoffsPass_ExtendOngoingSicknessToTheRelevantPeriodEnd()
    {
        var rules = new ReportingDeadlines(new(DayOfWeek.Friday, new(12, 0)), new(5, new(15, 0)));
        var friday = new DateOnly(2026, 9, 25);
        var noon = new DateTimeOffset(2026, 9, 25, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(
            friday,
            ReportingDeadlineSchedule.SicknessHorizon(rules, friday, noon.AddMinutes(-1), "UTC")
        );
        Assert.Equal(
            new DateOnly(2026, 9, 27),
            ReportingDeadlineSchedule.SicknessHorizon(rules, friday, noon, "UTC")
        );
        Assert.Equal(
            new DateOnly(2026, 9, 30),
            ReportingDeadlineSchedule.SicknessHorizon(rules, friday, noon.AddHours(3), "UTC")
        );
    }

    [Fact]
    public void ReportingDeadline_IncompleteThenSubmittedAfterCutoff_ReportsOverdueThenCompletedLate()
    {
        var due = new DateTimeOffset(2026, 9, 25, 12, 0, 0, TimeSpan.Zero);
        var deadline = new ReportingDeadline(due, "UTC");
        var incomplete = new ReportingCoverage(40, 32, 0, 0, 8, 8, false);
        var complete = incomplete with { SubmittedWorkHours = 40, UnreportedHours = 0 };

        Assert.Equal(
            ReportingDeadlineStatus.Due,
            ReportingCoverageCalculator.DeadlineStatus(incomplete, deadline, due.AddTicks(-1), 32)
        );
        Assert.Equal(
            ReportingDeadlineStatus.Overdue,
            ReportingCoverageCalculator.DeadlineStatus(incomplete, deadline, due, 32)
        );
        Assert.Equal(
            ReportingDeadlineStatus.CompletedLate,
            ReportingCoverageCalculator.DeadlineStatus(complete, deadline, due.AddDays(3), 32)
        );
        Assert.Equal(
            ReportingDeadlineStatus.Complete,
            ReportingCoverageCalculator.DeadlineStatus(complete, deadline, due.AddDays(3), 40)
        );
    }
}
