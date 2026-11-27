using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal readonly record struct ReviewRecurrencePolicy
{
    internal static readonly ReviewRecurrencePolicy Suggested = new(false, 12, 1);
    internal const int MaxIntervalMonths = 120;

    internal ReviewRecurrencePolicy(bool enabled, int intervalMonths, int preparationLeadMonths)
    {
        if (
            intervalMonths is < 1 or > MaxIntervalMonths
            || preparationLeadMonths < 0
            || preparationLeadMonths > intervalMonths
        )
            throw new GrowthValidationException("growth.review-recurrence.invalid-timing");

        Enabled = enabled;
        IntervalMonths = intervalMonths;
        PreparationLeadMonths = preparationLeadMonths;
    }

    internal bool Enabled { get; }
    internal int IntervalMonths { get; }
    internal int PreparationLeadMonths { get; }

    internal DateOnly? TargetOn(DateOnly? lastClosedOn, DateOnly? firstTargetOn) =>
        lastClosedOn?.AddMonths(IntervalMonths) ?? firstTargetOn;

    internal DateOnly PrepareOn(DateOnly targetOn)
    {
        var precedingMonths = (targetOn.Year - 1) * 12 + targetOn.Month - 1;
        return precedingMonths < PreparationLeadMonths
            ? DateOnly.MinValue
            : targetOn.AddMonths(-PreparationLeadMonths);
    }
}
