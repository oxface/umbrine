using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews
{
    internal async Task<IQueryable<GrowthInboxRow>> PendingInboxWorkAsync(
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var canOwn = grants.Contains(GrowthPermissions.ManageOwnRoadmap);
        var canApprove = grants.Contains(GrowthPermissions.ApproveAssignedObjectives);
        var person = canOwn || canApprove ? await FindLinkedActorAsync(cancellationToken) : null;
        var personId = person?.Id ?? Guid.Empty;
        var assigned = AssignedRoadmaps(person?.UserId ?? Guid.Empty, personId);
        var hasActor = person?.UserId != null;

        return from objective in db.RoadmapObjectives.AsNoTracking()
            join roadmap in db.Roadmaps.AsNoTracking() on objective.RoadmapId equals roadmap.Id
            join review in db.ObjectiveReviews.AsNoTracking()
                on objective.Id equals review.ObjectiveId
            where
                hasActor
                && roadmap.State == RoadmapState.Active
                && objective.State != RoadmapObjectiveState.Cancelled
                && objective.State != RoadmapObjectiveState.Accepted
                && (
                    (
                        canApprove
                        && (
                            objective.PendingCancellationId != null
                            || review.Status == ObjectiveReviewStatus.AgreementPending
                            || review.Status == ObjectiveReviewStatus.ClaimPending
                        )
                        && assigned.Any(x => x.Id == roadmap.Id)
                    )
                    || (
                        canOwn
                        && roadmap.PersonId == personId
                        && objective.PendingCancellationId == null
                        && review.Status == ObjectiveReviewStatus.ClaimReturned
                    )
                )
            select new GrowthInboxRow
            {
                Id = objective.Id,
                Action =
                    objective.PendingCancellationId != null
                        ? GrowthInboxAction.ReviewObjectiveCancellation
                    : review.Status == ObjectiveReviewStatus.AgreementPending
                        ? GrowthInboxAction.ReviewAgreement
                    : review.Status == ObjectiveReviewStatus.ClaimPending
                        ? GrowthInboxAction.ReviewClaim
                    : GrowthInboxAction.ReviseClaim,
                PersonId = roadmap.PersonId,
                Title = objective.Content.Title,
                ObjectiveSlug = objective.Slug,
                ReviewId = null,
                DisplayName = "",
                StageName = "",
                NeedsRevision = false,
                SubmissionId = null,
                DueOn = null,
                SkillCount = 0,
                RecordedCount = 0,
            };
    }
}
