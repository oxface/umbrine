using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.ObjectiveReviews;

/// <summary>Serializes objective source changes and review transitions in the caller's transaction.</summary>
/// <remarks>Requires an already-authorized objective and active transaction. Reloads tracked state
/// after the tenant-qualified row lock; does not flush or commit the caller's changes.</remarks>
internal static class ObjectiveWriteLock
{
    internal static async Task<RoadmapObjective> AcquireAsync(
        GrowthDbContext db,
        RoadmapObjective objective,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await RoadmapWriteLock.AcquireAsync(
            db,
            objective.RoadmapId,
            cancellationToken
        );
        roadmap.RequireActive();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM growth.roadmap_objectives WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {objective.Id} FOR UPDATE",
            cancellationToken
        );
        db.Entry(objective).State = EntityState.Detached;
        return await db.RoadmapObjectives.SingleAsync(x => x.Id == objective.Id, cancellationToken);
    }

    internal static async Task<ObjectiveReview?> ReviewAsync(
        GrowthDbContext db,
        Guid objectiveId,
        CancellationToken cancellationToken
    )
    {
        var review = await db.ObjectiveReviews.SingleOrDefaultAsync(
            x => x.ObjectiveId == objectiveId,
            cancellationToken
        );
        if (review is not null)
            await db.Entry(review).ReloadAsync(cancellationToken);
        return review;
    }

    internal static bool SameScope(ObjectiveAgreementScope a, ObjectiveAgreementScope b) =>
        a.Activities == b.Activities
        && a.EvidenceExpectations == b.EvidenceExpectations
        && a.Requirements.SequenceEqual(b.Requirements);

    internal static ObjectiveAgreementScope Scope(RoadmapObjective objective) =>
        new(
            objective.Content.Title,
            objective.Content.Activities,
            objective.Content.EvidenceExpectations,
            objective.Content.DueOn,
            objective.Content.Requirements.ToArray()
        );
}
