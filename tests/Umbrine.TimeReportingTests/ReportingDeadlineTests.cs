using Umbrine.Access.Contracts;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReportingTests;

public sealed class ReportingDeadlineTests
{
    private static readonly WorkingCalendar Calendar = new(
        "UTC",
        [
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
        ],
        [],
        0
    );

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
            ReportingDeadlineSchedule.Validate(new(null, new(-28, new(12, 0))))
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
            Calendar with
            {
                TimeZoneId = "America/New_York",
            }
        );
        var repeated = ReportingDeadlineSchedule.For(
            rules with
            {
                Weekly = new(DayOfWeek.Sunday, new(1, 30)),
            },
            ReportingCoveragePeriod.Week,
            fall,
            Calendar with
            {
                TimeZoneId = "America/New_York",
            }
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
            ReportingDeadlineSchedule.SicknessHorizon(
                (_, _) => rules,
                friday,
                noon.AddMinutes(-1),
                Calendar
            )
        );
        Assert.Equal(
            new DateOnly(2026, 9, 27),
            ReportingDeadlineSchedule.SicknessHorizon((_, _) => rules, friday, noon, Calendar)
        );
        Assert.Equal(
            new DateOnly(2026, 9, 30),
            ReportingDeadlineSchedule.SicknessHorizon(
                (_, _) => rules,
                friday,
                noon.AddHours(3),
                Calendar
            )
        );
    }

    [Fact]
    public void WeeklyDeadline_FollowingWeekAndObservedHoliday_RollsForward()
    {
        var calendar = Calendar with
        {
            Holidays = [new(new(2026, 11, 1), "Holiday", new(2026, 11, 2))],
        };
        var period = ReportingCoveragePeriod.Week;
        var range = ReportingDateRange.For(period, new(2026, 10, 30));
        var rules = new ReportingDeadlines(
            new(DayOfWeek.Monday, new(12, 0), true, ReportingDeadlineRollover.NextWorkingDay),
            null
        );

        var cutoff = ReportingDeadlineSchedule.For(rules, period, range, calendar);

        Assert.Equal(new DateTimeOffset(2026, 11, 3, 12, 0, 0, TimeSpan.Zero), cutoff!.DueAt);
        Assert.Equal(
            new DateOnly(2026, 10, 30),
            ReportingDeadlineSchedule.SicknessHorizon(
                (_, _) => rules,
                new(2026, 10, 30),
                new(2026, 10, 30, 23, 0, 0, TimeSpan.Zero),
                calendar
            )
        );
    }

    [Theory]
    [InlineData(-2, true, 11, 4)]
    [InlineData(-2, false, 11, 2)]
    [InlineData(2, true, 10, 29)]
    [InlineData(2, false, 10, 29)]
    public void MonthEndDeadline_OffsetsUseTheConfiguredDayBasis(
        int daysBeforeEnd,
        bool workingDays,
        int month,
        int day
    )
    {
        var calendar = Calendar with { Holidays = [new(new(2026, 11, 2), "Holiday", null)] };
        var period = ReportingCoveragePeriod.Month;
        var range = ReportingDateRange.For(period, new(2026, 10, 12));
        var rules = new ReportingDeadlines(null, new(daysBeforeEnd, new(16, 0), workingDays));

        var cutoff = ReportingDeadlineSchedule.For(rules, period, range, calendar);

        Assert.Equal(new DateTimeOffset(2026, month, day, 16, 0, 0, TimeSpan.Zero), cutoff!.DueAt);
    }

    [Fact]
    public void ReportingDeadline_OverrideAppliesOnlyToItsPeriod()
    {
        var month = ReportingCoveragePeriod.Month;
        var week = ReportingCoveragePeriod.Week;
        var exception = new ReportingDeadlineOverride(
            month,
            new(2026, 10, 1),
            new(2026, 11, 1),
            new(9, 0)
        );
        var rules = new ReportingDeadlines(
            null,
            new(0, new(16, 0), Rollover: ReportingDeadlineRollover.PreviousWorkingDay),
            [exception]
        );
        ReportingDeadlineSchedule.Validate(rules);

        var october = ReportingDeadlineSchedule.For(
            rules,
            month,
            ReportingDateRange.For(month, new(2026, 10, 30)),
            Calendar
        );
        var january = ReportingDeadlineSchedule.For(
            rules,
            month,
            ReportingDateRange.For(month, new(2027, 1, 30)),
            Calendar
        );

        Assert.Equal(new DateTimeOffset(2026, 11, 1, 9, 0, 0, TimeSpan.Zero), october!.DueAt);
        Assert.Equal(new DateTimeOffset(2027, 1, 29, 16, 0, 0, TimeSpan.Zero), january!.DueAt);
        Assert.Null(
            ReportingDeadlineSchedule.For(
                rules,
                week,
                ReportingDateRange.For(week, new(2026, 10, 30)),
                Calendar
            )
        );
        Assert.Throws<TimeReportingValidationException>(() =>
            ReportingDeadlineSchedule.Validate(rules with { Overrides = [exception, exception] })
        );
        Assert.Throws<TimeReportingValidationException>(() =>
            ReportingDeadlineSchedule.Validate(
                rules with
                {
                    Overrides = [exception with { PeriodStart = new(2026, 10, 2) }],
                }
            )
        );
    }

    [Fact]
    public void ReportingDeadlines_ChangesPreserveCompletedPeriods()
    {
        var settings = new OrganizationReportingSettings(Guid.NewGuid());
        var initial = new ReportingDeadlines(new(DayOfWeek.Friday, new(12, 0)), new(2, new(12, 0)));
        var next = new ReportingDeadlines(null, new(-3, new(16, 0)));
        var current = new DateOnly(2026, 11, 3);
        var initialSavedAt = new DateTimeOffset(2026, 10, 3, 9, 0, 0, TimeSpan.Zero);
        var nextSavedAt = new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);
        settings.Replace(
            ReportingPolicy.Initial,
            initial,
            0,
            current.AddMonths(-1),
            initialSavedAt
        );
        settings.Replace(ReportingPolicy.Initial, next, 1, current, nextSavedAt);

        var weekly = ReportingCoveragePeriod.Week;
        var monthly = ReportingCoveragePeriod.Month;
        Assert.Equal(
            initial,
            settings.DeadlinesFor(weekly, ReportingDateRange.For(weekly, current.AddDays(-7)))
        );
        Assert.Equal(
            initialSavedAt,
            settings
                .DeadlineRevisionFor(weekly, ReportingDateRange.For(weekly, current.AddDays(-7)))
                ?.RecordedAt
        );
        Assert.Equal(
            initial,
            settings.DeadlinesFor(monthly, ReportingDateRange.For(monthly, current.AddMonths(-1)))
        );
        Assert.Equal(next, settings.DeadlinesFor(weekly, ReportingDateRange.For(weekly, current)));
        Assert.Equal(
            nextSavedAt,
            settings
                .DeadlineRevisionFor(weekly, ReportingDateRange.For(weekly, current))
                ?.RecordedAt
        );
        Assert.Equal(
            next,
            settings.DeadlinesFor(monthly, ReportingDateRange.For(monthly, current.AddMonths(1)))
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
