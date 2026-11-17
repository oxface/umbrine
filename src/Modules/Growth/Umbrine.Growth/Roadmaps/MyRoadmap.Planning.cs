using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Roadmaps;

internal sealed partial class MyRoadmap
{
    /// <summary>Creates and flushes ordinary planned objectives in the caller's transaction; never commits or requests agreement.</summary>
    internal async Task<IReadOnlyList<RoadmapObjectiveDetail>> CreatePlannedObjectivesCoreAsync(
        Guid roadmapId,
        long expectedVersion,
        IReadOnlyList<RoadmapObjectiveDraft> drafts,
        CancellationToken cancellationToken
    )
    {
        await RequireRoadmapAsync(roadmapId, cancellationToken);
        var roadmap = await RoadmapWriteLock.AcquireAsync(db, roadmapId, cancellationToken);
        await RequireRoadmapAsync(roadmapId, cancellationToken);
        roadmap.RequireActive();
        if (roadmap.Version != expectedVersion)
            throw new GrowthConflictException();
        foreach (var draft in drafts)
        {
            RoadmapRules.ValidateObjective(draft);
            await framework.ValidateRequirementsAsync(draft.Requirements, cancellationToken);
        }

        var results = new List<RoadmapObjectiveDetail>();
        foreach (var draft in drafts)
        {
            var objective = RoadmapObjective.Create(roadmap, clock.GetUtcNow());
            objective.Save(draft, objective.Version);
            db.RoadmapObjectives.Add(objective);
            audit.Stage(
                "roadmap-objective",
                objective.Id,
                objective.Version,
                "roadmap-objective.created",
                objective.ToDetail()
            );
            results.Add(objective.ToDetail());
        }

        await SaveChangesAsync(cancellationToken);
        return results;
    }
}
