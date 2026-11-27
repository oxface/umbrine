using Umbrine.Growth.Contracts;
using Umbrine.Growth.ObjectiveReviews;

namespace Umbrine.Growth.Roadmaps;

internal sealed partial class MyRoadmap
{
    public async Task<RoadmapObjectiveDetail> CreateObjectiveAsync(
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        await RequireRoadmapAsync(roadmapId, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var roadmap = await RoadmapWriteLock.AcquireAsync(db, roadmapId, cancellationToken);
        await RequireRoadmapAsync(roadmapId, cancellationToken);
        roadmap.RequireActive();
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
            current => current.Save(request.Content, request.ExpectedVersion),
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
            current => current.Start(expectedVersion),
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
            current => current.Complete(request, clock.GetUtcNow()),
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
            current => current.Reopen(expectedVersion),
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
            current => current.Cancel(request),
            "roadmap-objective.cancelled",
            cancellationToken
        );
    }

    private async Task<RoadmapObjectiveDetail> ChangeObjectiveAsync(
        RoadmapObjective objective,
        Action<RoadmapObjective> change,
        string action,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        objective = await ObjectiveWriteLock.AcquireAsync(db, objective, cancellationToken);
        await RequireRoadmapAsync(objective.RoadmapId, cancellationToken);
        var review = await ObjectiveWriteLock.ReviewAsync(db, objective.Id, cancellationToken);
        if (review?.Status is ObjectiveReviewStatus.Accepted or ObjectiveReviewStatus.Cancelled)
            throw new GrowthConflictException();
        if (action == "roadmap-objective.cancelled" && review?.HasAgreedWork == true)
            throw new GrowthValidationException("growth.review.joint-cancellation-required");
        var before = ObjectiveWriteLock.Scope(objective);
        change(objective);
        if (
            review is not null
            && (
                objective.State == RoadmapObjectiveState.Cancelled
                || !ObjectiveWriteLock.SameScope(before, ObjectiveWriteLock.Scope(objective))
            )
        )
            review.InvalidateScope();
        if (review is not null && objective.State == RoadmapObjectiveState.Cancelled)
            review.Status = ObjectiveReviewStatus.Draft;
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
