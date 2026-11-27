using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed class ReviewRecurrenceSettings
{
    private ReviewRecurrenceSettings() { }

    internal ReviewRecurrenceSettings(Guid organizationId)
    {
        OrganizationId = organizationId;
        IntervalMonths = ReviewRecurrencePolicy.Suggested.IntervalMonths;
        PreparationLeadMonths = ReviewRecurrencePolicy.Suggested.PreparationLeadMonths;
    }

    public Guid OrganizationId { get; private set; }
    public bool Enabled { get; private set; }
    public int IntervalMonths { get; private set; }
    public int PreparationLeadMonths { get; private set; }
    public long Version { get; private set; }
    public string CareerLevelsJson { get; private set; } = "[]";

    internal ReviewRecurrencePolicy Policy => new(Enabled, IntervalMonths, PreparationLeadMonths);

    internal CareerLevelReviewCadence[] CareerLevels =>
        JsonSerializer.Deserialize<CareerLevelReviewCadence[]>(CareerLevelsJson)!;

    internal void Change(
        ReviewRecurrencePolicy policy,
        IReadOnlyList<CareerLevelReviewCadence> careerLevels,
        long expectedVersion
    )
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();

        if (careerLevels.Count > 64)
            throw new GrowthValidationException("growth.review-recurrence.invalid-levels");

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalized = careerLevels
            .Select(level =>
            {
                var name = level.CareerLevel?.Trim() ?? "";
                if (name.Length is 0 or > 100 || !names.Add(name))
                    throw new GrowthValidationException("growth.review-recurrence.invalid-levels");

                var timing = new ReviewRecurrencePolicy(
                    level.Enabled,
                    level.IntervalMonths,
                    level.PreparationLeadMonths
                );
                return new CareerLevelReviewCadence(
                    name,
                    timing.Enabled,
                    timing.IntervalMonths,
                    timing.PreparationLeadMonths
                );
            })
            .ToArray();

        Enabled = policy.Enabled;
        IntervalMonths = policy.IntervalMonths;
        PreparationLeadMonths = policy.PreparationLeadMonths;
        CareerLevelsJson = JsonSerializer.Serialize(normalized);
        Version++;
    }
}
