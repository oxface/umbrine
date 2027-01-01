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
}
