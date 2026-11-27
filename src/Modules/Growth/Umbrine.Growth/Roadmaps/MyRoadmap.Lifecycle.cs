using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Roadmaps;

internal sealed partial class MyRoadmap
{
    public async Task<MyRoadmapWorkspace> GetRoadmapAsync(
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        var roadmap =
            await db
                .Roadmaps.AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == roadmapId && x.PersonId == person.Id,
                    cancellationToken
                )
            ?? throw new GrowthNotFoundException();
        return new(person.Slug, person.DisplayName, roadmap.ToDetail());
    }

    public async Task<PagedResult<RoadmapSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        return await RoadmapQueries.ListAsync(db, person.Id, page, cancellationToken);
    }

    public async Task<RoadmapDetail> CloseAsync(
        Guid roadmapId,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await RequireRoadmapAsync(roadmapId, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var roadmap = await RoadmapWriteLock.AcquireAsync(db, roadmapId, cancellationToken);
        await RequireRoadmapAsync(roadmapId, cancellationToken);
        if (
            await (
                from review in db.ObjectiveReviews
                join objective in db.RoadmapObjectives on review.ObjectiveId equals objective.Id
                where
                    objective.RoadmapId == roadmapId
                    && (
                        objective.PendingCancellationId != null
                        || review.Status == ObjectiveReviewStatus.AgreementPending
                        || review.Status == ObjectiveReviewStatus.ClaimPending
                    )
                select review
            ).AnyAsync(cancellationToken)
        )
            throw new GrowthValidationException("growth.roadmap.pending-reviews");

        roadmap.Close(expectedVersion, clock.GetUtcNow());
        audit.Stage("roadmap", roadmap.Id, roadmap.Version, "roadmap.closed", roadmap.ToDetail());
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return roadmap.ToDetail();
    }
}
