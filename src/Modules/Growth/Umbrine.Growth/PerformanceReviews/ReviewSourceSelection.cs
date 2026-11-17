using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

/// <summary>Selects retained work revisions without conflating work dates or independent rubric-point findings.</summary>
internal static class ReviewSourceSelection
{
    public static IReadOnlyList<ReviewSource> LatestExperience(IEnumerable<ReviewSource> sources)
    {
        var retained = sources.ToArray();
        var latest = retained
            .Where(x => x.Kind == "experience" && x.Experience is { Records.Count: > 0 })
            .GroupBy(x => (x.ScopeKey, x.SkillSlug))
            .Select(group =>
                group
                    .OrderByDescending(x => x.Experience!.Records.Max(record => record.Version))
                    .ThenByDescending(x => x.Id)
                    .First()
                    .Id
            )
            .ToHashSet();
        return retained
            .Where(x =>
                x.Kind != "experience"
                || x.Experience is not { Records.Count: > 0 }
                || latest.Contains(x.Id)
            )
            .ToArray();
    }

    public static IReadOnlyList<ReviewSource> ForPreparation(IEnumerable<ReviewSource> sources) =>
        LatestExperience(sources)
            .GroupBy(source =>
                (
                    source.Kind,
                    source.ScopeKey,
                    source.SkillSlug,
                    source.Revision,
                    source.LevelKey,
                    source.PointKey
                )
            )
            .Select(group =>
                group
                    .OrderByDescending(source => source.AssessedAt)
                    .ThenByDescending(source => source.Id)
                    .First()
            )
            .ToArray();
}
