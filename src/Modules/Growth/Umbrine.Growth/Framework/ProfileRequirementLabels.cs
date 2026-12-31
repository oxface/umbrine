using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Framework;

/// <summary>Resolves pinned profile requirements to the exact name and level label of each pinned skill revision.</summary>
/// <remarks>
/// One tenant-scoped query per read, driven by the persisted requirement rows of the selected profile
/// revisions (at most 500 per revision). It loads no rubric points or source provenance. A requirement
/// that does not resolve is an invariant breach, so the read fails instead of returning a partial list.
/// </remarks>
internal static class ProfileRequirementLabels
{
    internal static async Task<IReadOnlyDictionary<int, TargetProfileRevision>> ResolveAsync(
        GrowthDbContext db,
        IReadOnlyCollection<TargetProfileRevisionRow> revisions,
        CancellationToken cancellationToken
    )
    {
        if (revisions.Count == 0)
            return new Dictionary<int, TargetProfileRevision>();

        var profileId = revisions.Select(x => x.ProfileId).Distinct().Single();
        var numbers = revisions.Select(x => x.Number).ToArray();
        var rows = await (
            from requirement in db.Set<TargetProfileRequirement>().AsNoTracking()
            join skill in db.SkillRevisions.AsNoTracking().IgnoreAutoIncludes()
                on new { requirement.SkillId, Number = requirement.SkillRevision } equals new
                {
                    skill.SkillId,
                    skill.Number,
                }
            join level in db.SkillLevels.AsNoTracking().IgnoreAutoIncludes()
                on new
                {
                    requirement.SkillId,
                    Revision = requirement.SkillRevision,
                    Key = requirement.LevelKey,
                } equals new
                {
                    level.SkillId,
                    level.Revision,
                    level.Key,
                }
            where requirement.ProfileId == profileId && numbers.Contains(requirement.Revision)
            orderby requirement.Revision, requirement.Position
            select new
            {
                requirement.Revision,
                Detail = new ProfileRequirementDetail(
                    requirement.SkillSlug,
                    requirement.SkillRevision,
                    requirement.LevelKey,
                    skill.Name,
                    level.Label
                ),
            }
        ).ToArrayAsync(cancellationToken);
        var resolved = rows.ToLookup(x => x.Revision, x => x.Detail);

        return revisions.ToDictionary(
            revision => revision.Number,
            revision => revision.ToDetail(Matching(revision, resolved[revision.Number].ToArray()))
        );
    }

    /// <summary>Returns the resolved list only when it covers the revision's requirements exactly and in order.</summary>
    internal static IReadOnlyList<ProfileRequirementDetail> Matching(
        TargetProfileRevisionRow revision,
        IReadOnlyList<ProfileRequirementDetail> resolved
    )
    {
        var requirements = revision.ToDraft().Requirements;
        if (
            !requirements.SequenceEqual(
                resolved.Select(x => new ProfileRequirement(x.SkillSlug, x.Revision, x.LevelKey))
            )
        )
            throw new InvalidOperationException(
                "A pinned profile requirement did not resolve to its published skill level."
            );

        return resolved;
    }
}
