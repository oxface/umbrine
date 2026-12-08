using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.Mentoring;

internal sealed partial class SharedRoadmaps
{
    public async Task<SkillRevision> SkillAsync(
        string personSlug,
        string skillSlug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        var roadmaps = await ReadFrameworkRoadmapsAsync(personSlug, cancellationToken);
        var roadmapIds = roadmaps.Select(roadmap => roadmap.Id).ToArray();
        if (
            roadmaps.Any(roadmap =>
                roadmap.Content.Baselines.Any(baseline =>
                    baseline.SkillSlug == skillSlug && baseline.Revision == revision
                )
            )
            || await audit.HasRoadmapBaselineAsync(
                roadmapIds,
                skillSlug,
                revision,
                cancellationToken
            )
        )
            return await framework.RequireSkillAsync(skillSlug, revision, cancellationToken);

        var objectives = await db
            .RoadmapObjectives.AsNoTracking()
            .Where(objective => roadmapIds.Contains(objective.RoadmapId))
            .ToArrayAsync(cancellationToken);
        if (
            objectives.Any(objective =>
                objective.Content.Requirements.Any(requirement =>
                    requirement.SkillSlug == skillSlug && requirement.Revision == revision
                )
            )
            || await audit.HasObjectiveRequirementAsync(
                objectives.Select(objective => objective.Id).ToArray(),
                skillSlug,
                revision,
                cancellationToken
            )
        )
            return await framework.RequireSkillAsync(skillSlug, revision, cancellationToken);

        foreach (var reference in await ReadFrameworkProfilesAsync(roadmaps, cancellationToken))
        {
            var profile = await framework.RequireProfileAsync(
                reference.Slug,
                reference.Revision,
                cancellationToken
            );
            if (
                profile.Content.Requirements.Any(requirement =>
                    requirement.SkillSlug == skillSlug && requirement.Revision == revision
                )
            )
                return await framework.RequireSkillAsync(skillSlug, revision, cancellationToken);
        }

        throw new GrowthNotFoundException();
    }

    public async Task<TargetProfileRevision> ProfileAsync(
        string personSlug,
        string profileSlug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        var roadmaps = await ReadFrameworkRoadmapsAsync(personSlug, cancellationToken);
        var profiles = await ReadFrameworkProfilesAsync(roadmaps, cancellationToken);
        if (!profiles.Contains(new RoadmapProfileReference(profileSlug, revision)))
            throw new GrowthNotFoundException();

        return await framework.RequireProfileAsync(profileSlug, revision, cancellationToken);
    }

    // Only current or retained roadmap/objective snapshots contribute contextual access.
    // Historical assessment source documents, assistant state and unrelated audits are excluded.
    private async Task<Roadmap[]> ReadFrameworkRoadmapsAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        var person = await access.RequireAssignedAsync(personSlug, cancellationToken);
        return await (await access.ReadableRoadmapsAsync(cancellationToken))
            .Where(roadmap => roadmap.PersonId == person.Id)
            .ToArrayAsync(cancellationToken);
    }

    private async Task<RoadmapProfileReference[]> ReadFrameworkProfilesAsync(
        Roadmap[] roadmaps,
        CancellationToken cancellationToken
    )
    {
        var retained = await audit.ReadRetainedProfilesAsync(
            roadmaps.Select(roadmap => roadmap.Id).ToArray(),
            cancellationToken
        );
        return roadmaps
            .Select(roadmap => roadmap.Content.TargetProfile)
            .OfType<RoadmapProfileReference>()
            .Union(retained)
            .ToArray();
    }
}
