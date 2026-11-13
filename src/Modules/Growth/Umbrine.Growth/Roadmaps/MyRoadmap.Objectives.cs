using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Roadmaps;

internal sealed partial class MyRoadmap
{
    public async Task<RoadmapObjectiveDetail> CreateObjectiveAsync(
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RequireRoadmapAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var objective = RoadmapObjective.Create(roadmap, clock.GetUtcNow());
        db.RoadmapObjectives.Add(objective);
        audit.Stage(
            "roadmap-objective",
            objective.Id,
            objective.Version,
            "roadmap-objective.created",
            objective.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return objective.ToDetail();
    }

    public async Task<RoadmapObjectiveDetail> SaveObjectiveAsync(
        string slug,
        SaveRoadmapObjective request,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(slug, cancellationToken);
        objective.EnsureVersion(request.ExpectedVersion);
        RoadmapRules.ValidateObjective(request.Content);
        await framework.ValidateRequirementsAsync(request.Content.Requirements, cancellationToken);
        return await ChangeObjectiveAsync(
            objective,
            () => objective.Save(request.Content, request.ExpectedVersion),
            "roadmap-objective.saved",
            cancellationToken
        );
    }

    public async Task<RoadmapObjectiveDetail> StartObjectiveAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(slug, cancellationToken);
        return await ChangeObjectiveAsync(
            objective,
            () => objective.Start(expectedVersion),
            "roadmap-objective.started",
            cancellationToken
        );
    }

    public async Task<RoadmapObjectiveDetail> CompleteObjectiveAsync(
        string slug,
        CompleteRoadmapObjective request,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(slug, cancellationToken);
        return await ChangeObjectiveAsync(
            objective,
            () => objective.Complete(request, clock.GetUtcNow()),
            "roadmap-objective.self-completed",
            cancellationToken
        );
    }

    public async Task<RoadmapObjectiveDetail> ReopenObjectiveAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(slug, cancellationToken);
        return await ChangeObjectiveAsync(
            objective,
            () => objective.Reopen(expectedVersion),
            "roadmap-objective.reopened",
            cancellationToken
        );
    }

    public async Task<RoadmapObjectiveDetail> CancelObjectiveAsync(
        string slug,
        CancelRoadmapObjective request,
        CancellationToken cancellationToken
    )
    {
        var objective = await RequireObjectiveAsync(slug, cancellationToken);
        return await ChangeObjectiveAsync(
            objective,
            () => objective.Cancel(request),
            "roadmap-objective.cancelled",
            cancellationToken
        );
    }

    private async Task<RoadmapObjectiveDetail> ChangeObjectiveAsync(
        RoadmapObjective objective,
        Action change,
        string action,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        change();
        audit.Stage(
            "roadmap-objective",
            objective.Id,
            objective.Version,
            action,
            objective.ToDetail()
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return objective.ToDetail();
    }
}
