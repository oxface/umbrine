using Umbrine.Growth.Contracts;
using Umbrine.Growth.Experience;

namespace Umbrine.InferenceTests;

public sealed class GrowthExperienceMathTests
{
    private static ExperienceSnapshot Record(
        Guid id,
        int version,
        DateOnly start,
        DateOnly end,
        decimal months,
        string skill = "dotnet"
    ) =>
        new(
            id,
            version,
            new(
                "Work",
                "Product",
                start,
                end,
                "Regular use",
                "Implemented services",
                [new(skill, skill, months)],
                []
            )
        );

    [Fact]
    public void CalendarMonths_LeapFebruaryAndPartialMonths_UsesActualMonthLengths()
    {
        Assert.Equal(1, ExperienceMath.CalendarMonths(new(2024, 2, 1), new(2024, 2, 29)));
        Assert.Equal(0.5m, ExperienceMath.CalendarMonths(new(2026, 4, 16), new(2026, 4, 30)));
    }

    [Fact]
    public void Calculate_ParallelSameSkill_DoesNotDoubleCreditTime()
    {
        ExperienceSnapshot[] records =
        [
            Record(Guid.NewGuid(), 1, new(2026, 1, 1), new(2026, 6, 30), 6),
            Record(Guid.NewGuid(), 1, new(2026, 1, 1), new(2026, 6, 30), 3),
        ];
        var result = ExperienceMath.Calculate("dotnet", ".NET", records, new(1, 6, "Policy"));
        Assert.Equal(6, result.ActiveMonths);
        Assert.Equal(1, result.Xp);
    }

    [Fact]
    public void Calculate_PartialOverlapAndBreaks_PreservesDistinctActivePeriods()
    {
        ExperienceSnapshot[] records =
        [
            Record(Guid.NewGuid(), 1, new(2026, 1, 1), new(2026, 6, 30), 3),
            Record(Guid.NewGuid(), 1, new(2026, 4, 1), new(2026, 9, 30), 6),
            Record(Guid.NewGuid(), 1, new(2026, 11, 1), new(2026, 11, 30), 1),
        ];
        var result = ExperienceMath.Calculate("dotnet", ".NET", records, new(1, 6, "Policy"));
        Assert.Equal(8.5m, result.ActiveMonths);
        Assert.Equal(1.4167m, result.Xp);
    }

    [Fact]
    public void Calculate_RevisedSourceAndMultipleSkills_UsesLatestSelectedEntryVersionPerSkill()
    {
        var id = Guid.NewGuid();
        ExperienceSnapshot[] records =
        [
            Record(id, 1, new(2026, 1, 1), new(2026, 6, 30), 6),
            Record(id, 2, new(2026, 1, 1), new(2026, 6, 30), 3),
            Record(Guid.NewGuid(), 1, new(2026, 1, 1), new(2026, 6, 30), 6, "other"),
        ];
        Assert.Equal(3, ExperienceMath.Calculate("dotnet", ".NET", records, null).ActiveMonths);
        Assert.Null(ExperienceMath.Calculate("dotnet", ".NET", records, null).Xp);
        Assert.Equal(
            6,
            ExperienceMath.Calculate("other", "Other", records, new(2, 3, "Policy")).ActiveMonths
        );
    }

    // The former per-month loop, kept as the reference for the closed form.
    private static decimal ReferenceCalendarMonths(DateOnly start, DateOnly end)
    {
        decimal total = 0;
        for (var cursor = start; cursor <= end; )
        {
            var boundary = new DateOnly(cursor.Year, cursor.Month, 1).AddMonths(1);
            var through = boundary > end ? end.AddDays(1) : boundary;
            total +=
                (decimal)(through.DayNumber - cursor.DayNumber)
                / DateTime.DaysInMonth(cursor.Year, cursor.Month);
            cursor = through;
        }

        return total;
    }

    // The former scan of every period at every boundary, kept as the reference for the sweep.
    private static decimal ReferenceTotal(IReadOnlyCollection<ExperiencePeriod> periods)
    {
        var rated = periods
            .Select(x => new
            {
                Start = x.StartsOn,
                End = x.EndsOn.AddDays(1),
                Rate = Math.Min(
                    1m,
                    x.ActiveMonths / ExperienceMath.CalendarMonths(x.StartsOn, x.EndsOn)
                ),
            })
            .ToArray();
        var boundaries = rated
            .SelectMany(x => new[] { x.Start, x.End })
            .Distinct()
            .Order()
            .ToArray();
        decimal total = 0;
        for (var i = 0; i < boundaries.Length - 1; i++)
        {
            var rate = rated
                .Where(x => x.Start <= boundaries[i] && x.End > boundaries[i])
                .Select(x => x.Rate)
                .DefaultIfEmpty(0)
                .Max();
            if (rate != 0)
                total +=
                    ExperienceMath.CalendarMonths(boundaries[i], boundaries[i + 1].AddDays(-1))
                    * rate;
        }

        return total;
    }

    [Fact]
    public void CalendarMonths_ClosedForm_MatchesPerMonthReference()
    {
        int[] lengths = [0, 1, 2, 14, 27, 28, 29, 30, 31, 58, 59, 60, 61, 364, 365, 366, 800];
        for (
            var start = new DateOnly(2023, 11, 25);
            start <= new DateOnly(2024, 3, 31);
            start = start.AddDays(1)
        )
            foreach (var length in lengths)
            {
                var end = start.AddDays(length);
                Assert.Equal(
                    decimal.Round(ReferenceCalendarMonths(start, end), 4),
                    decimal.Round(ExperienceMath.CalendarMonths(start, end), 4)
                );
            }

        Assert.Equal(1m / 29, ExperienceMath.CalendarMonths(new(2024, 2, 29), new(2024, 2, 29)));
        Assert.Equal(
            ReferenceCalendarMonths(new(2025, 12, 31), new(2026, 1, 1)),
            ExperienceMath.CalendarMonths(new(2025, 12, 31), new(2026, 1, 1))
        );
        Assert.Equal(0, ExperienceMath.CalendarMonths(new(2026, 1, 2), new(2026, 1, 1)));
        var today = new DateOnly(2026, 12, 10);
        Assert.Equal(
            decimal.Round(ReferenceCalendarMonths(DateOnly.MinValue, today), 4),
            decimal.Round(ExperienceMath.CalendarMonths(DateOnly.MinValue, today), 4)
        );
    }

    [Fact]
    public void Total_RandomOverlappingPeriods_MatchesPerBoundaryReference()
    {
        var random = new Random(20261210);
        var origin = new DateOnly(2024, 1, 1);
        for (var sample = 0; sample < 300; sample++)
        {
            var periods = Enumerable
                .Range(0, random.Next(1, 9))
                .Select(_ =>
                {
                    var start = origin.AddDays(random.Next(0, 700));
                    var end = start.AddDays(random.Next(0, 400));
                    var maximum = ExperienceMath.CalendarMonths(start, end);
                    var months = Math.Max(
                        0.0001m,
                        decimal.Round(maximum * random.Next(1, 101) / 100, 4)
                    );
                    return new ExperiencePeriod(start, end, months);
                })
                .ToArray();

            Assert.Equal(ReferenceTotal(periods), ExperienceMath.Total(periods));
        }
    }

    [Fact]
    public void Total_HigherRateEndingInsideLowerRate_ResumesLowerRate()
    {
        ExperiencePeriod[] periods =
        [
            new(new(2026, 1, 1), new(2026, 12, 31), 3),
            new(new(2026, 3, 1), new(2026, 4, 30), 2),
        ];

        Assert.Equal(4.5m, decimal.Round(ExperienceMath.Total(periods), 4));
        Assert.Equal(ReferenceTotal(periods), ExperienceMath.Total(periods));
    }

    [Fact]
    public void Total_EqualRateParallelPeriodEnds_KeepsRemainingPeriodRate()
    {
        ExperiencePeriod[] periods =
        [
            new(new(2026, 1, 1), new(2026, 6, 30), 3),
            new(new(2026, 3, 1), new(2026, 9, 30), 3.5m),
        ];

        Assert.Equal(4.5m, decimal.Round(ExperienceMath.Total(periods), 4));
        Assert.Equal(ReferenceTotal(periods), ExperienceMath.Total(periods));
    }

    [Fact]
    public void Total_EqualAndAdjacentBoundaries_CountsEachDayOnce()
    {
        ExperiencePeriod[] periods =
        [
            new(new(2026, 1, 1), new(2026, 3, 31), 3),
            new(new(2026, 1, 1), new(2026, 3, 31), 1.5m),
            new(new(2026, 4, 1), new(2026, 6, 30), 1.5m),
            new(new(2026, 3, 31), new(2026, 4, 1), 0.0001m),
            new(new(2026, 8, 15), new(2026, 8, 15), 0.0323m),
        ];

        Assert.Equal(4.5323m, decimal.Round(ExperienceMath.Total(periods), 4));
        Assert.Equal(ReferenceTotal(periods), ExperienceMath.Total(periods));
        Assert.Equal(0, ExperienceMath.Total([]));
    }

    [Fact]
    public void Calculate_StaleLongerVersionListedLast_UsesOnlyLatestVersion()
    {
        var id = Guid.NewGuid();
        ExperienceSnapshot[] records =
        [
            Record(id, 3, new(2026, 1, 1), new(2026, 3, 31), 3),
            Record(id, 1, new(2025, 1, 1), new(2025, 12, 31), 12),
            Record(id, 2, new(2026, 1, 1), new(2026, 6, 30), 6),
        ];

        Assert.Equal(3, ExperienceMath.Calculate("dotnet", ".NET", records, null).ActiveMonths);
    }
}
