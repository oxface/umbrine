using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Roadmaps;

/// <summary>Copies current approved performance review standing into a new plan after the owner has been admitted.</summary>
/// <remarks>Reads the existing projection, including withdrawals. Does not recalculate levels, mutate a prior plan,
/// or turn copied planning inputs into fresh assessment findings.</remarks>
internal sealed class RoadmapStartingLevels(IConfirmedSkillLevels standing)
{
    internal async Task<IReadOnlyList<RoadmapBaseline>> ListAsync(
        Guid personId,
        CancellationToken cancellationToken
    ) =>
        (await standing.ListAsync(personId, cancellationToken))
            .Where(x => x.ReviewId != null && !x.IsWithdrawn && x.LevelKey != null)
            .Select(x => new RoadmapBaseline(
                x.SkillSlug,
                x.Revision,
                x.LevelKey!,
                DateOnly.FromDateTime(x.ConfirmedAt.UtcDateTime),
                "Approved performance review",
                "Copied from approved standing when this roadmap was created.",
                x.ReviewId
            ))
            .ToArray();

    /// <summary>Accepts retained approved snapshots or exact current standing; source labels alone cannot assert provenance.</summary>
    internal async Task ValidateSourcesAsync(
        Guid personId,
        IReadOnlyList<RoadmapBaseline> entries,
        IReadOnlyList<RoadmapBaseline> retained,
        CancellationToken cancellationToken
    )
    {
        var additions = entries
            .Where(x => x.SourceReviewId != null && !retained.Any(old => SameRating(old, x)))
            .ToArray();
        if (additions.Length == 0)
            return;
        var current = await ListAsync(personId, cancellationToken);
        if (additions.Any(x => !current.Any(approved => SameRating(approved, x))))
            throw new GrowthValidationException("growth.roadmap.reference-invalid");
    }

    private static bool SameRating(RoadmapBaseline a, RoadmapBaseline b) =>
        a.SourceReviewId == b.SourceReviewId
        && a.SkillSlug == b.SkillSlug
        && a.Revision == b.Revision
        && a.LevelKey == b.LevelKey
        && a.AssessedOn == b.AssessedOn;
}
