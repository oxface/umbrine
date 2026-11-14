using System.Text.Json;
using Gloaming.Auditing.EntityFrameworkCore;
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
        var references = await ReferencesAsync(personSlug, cancellationToken);
        if (!references.Skills.Contains((skillSlug, revision)))
            throw new GrowthNotFoundException();
        return await framework.RequireSkillAsync(skillSlug, revision, cancellationToken);
    }

    public async Task<TargetProfileRevision> ProfileAsync(
        string personSlug,
        string profileSlug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        var references = await ReferencesAsync(personSlug, cancellationToken);
        if (!references.Profiles.Contains((profileSlug, revision)))
            throw new GrowthNotFoundException();
        return await framework.RequireProfileAsync(profileSlug, revision, cancellationToken);
    }

    // Only current or retained roadmap/objective snapshots contribute contextual access.
    // Historical assessment source documents, assistant state and unrelated audits are excluded.
    private async Task<(
        HashSet<(string, int)> Skills,
        HashSet<(string, int)> Profiles
    )> ReferencesAsync(string personSlug, CancellationToken cancellationToken)
    {
        var person = await access.RequireAssignedAsync(personSlug, cancellationToken);
        var roadmaps = await (await access.ReadableRoadmapsAsync(cancellationToken))
            .Where(x => x.PersonId == person.Id)
            .ToArrayAsync(cancellationToken);
        var roadmapIds = roadmaps.Select(x => x.Id).ToArray();
        var objectives = await db
            .RoadmapObjectives.AsNoTracking()
            .Where(x => roadmapIds.Contains(x.RoadmapId))
            .ToArrayAsync(cancellationToken);
        var skills = new HashSet<(string, int)>();
        var profiles = new HashSet<(string, int)>();
        foreach (var roadmap in roadmaps)
            AddPlan(roadmap.ToDetail().Content);
        foreach (var objective in objectives)
            AddRequirements(objective.Content.Requirements);

        var roadmapKeys = roadmapIds.Select(x => x.ToString("D")).ToArray();
        var objectiveKeys = objectives.Select(x => x.Id.ToString("D")).ToArray();
        var history = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x =>
                (x.SubjectType == "roadmap" && roadmapKeys.Contains(x.SubjectKey!))
                || (x.SubjectType == "roadmap-objective" && objectiveKeys.Contains(x.SubjectKey!))
            )
            .Select(x => new { x.SubjectType, x.Details })
            .ToArrayAsync(cancellationToken);
        foreach (var entry in history)
        {
            if (!entry.Details.TryGetProperty("Snapshot", out var snapshot))
                continue;
            if (entry.SubjectType == "roadmap")
                AddPlan(snapshot.Deserialize<RoadmapDetail>()!.Content);
            else
                AddRequirements(
                    snapshot.Deserialize<RoadmapObjectiveDetail>()!.Content.Requirements
                );
        }

        foreach (var (slug, revision) in profiles)
        {
            var profile = await framework.RequireProfileAsync(slug, revision, cancellationToken);
            foreach (var requirement in profile.Content.Requirements)
                skills.Add((requirement.SkillSlug, requirement.Revision));
        }

        return (skills, profiles);

        void AddPlan(RoadmapPlan plan)
        {
            if (plan.TargetProfile is { } target)
                profiles.Add((target.Slug, target.Revision));
            foreach (var baseline in plan.Baselines)
                skills.Add((baseline.SkillSlug, baseline.Revision));
        }

        void AddRequirements(IEnumerable<ObjectiveRequirement> requirements)
        {
            foreach (var requirement in requirements)
                skills.Add((requirement.SkillSlug, requirement.Revision));
        }
    }
}
