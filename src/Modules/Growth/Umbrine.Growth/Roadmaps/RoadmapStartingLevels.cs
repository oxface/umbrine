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

    /// <summary>Accepts an approved entry only when it exactly equals a retained snapshot or current standing.</summary>
    /// <remarks>Approved attribution (review, date, source label and notes) is server-owned, so neither a source label nor
    /// edited notes can assert or alter provenance. Owners may keep or remove an approved entry, or replace it with a
    /// provisional one.</remarks>
    internal async Task ValidateSourcesAsync(
        Guid personId,
        IReadOnlyList<RoadmapBaseline> entries,
        IReadOnlyList<RoadmapBaseline> retained,
        CancellationToken cancellationToken
    )
    {
        var additions = entries
            .Where(x => x.SourceReviewId != null && !retained.Contains(x))
            .ToArray();
        if (additions.Length == 0)
            return;

        var current = await ListAsync(personId, cancellationToken);
        if (additions.Any(x => !current.Contains(x)))
            throw new GrowthValidationException("growth.roadmap.reference-invalid");
    }
}
