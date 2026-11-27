using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews
{
    internal async Task<IQueryable<GrowthInboxRow>> PendingInboxWorkAsync(
        CancellationToken cancellationToken
    )
    {
        var work = await PendingObjectiveWorkAsync(
            includeAgreementReturns: false,
            cancellationToken
        );
        return work.Select(row => new GrowthInboxRow
        {
            Id = row.Objective.Id,
            Action =
                row.Objective.PendingCancellationId != null
                    ? GrowthInboxAction.ReviewObjectiveCancellation
                : row.Review.Status == ObjectiveReviewStatus.AgreementPending
                    ? GrowthInboxAction.ReviewAgreement
                : row.Review.Status == ObjectiveReviewStatus.ClaimPending
                    ? GrowthInboxAction.ReviewClaim
                : GrowthInboxAction.ReviseClaim,
            PersonId = row.Roadmap.PersonId,
            Title = row.Objective.Content.Title,
            ObjectiveSlug = row.Objective.Slug,
            ReviewId = null,
            DisplayName = "",
            StageName = "",
            NeedsRevision = false,
            SubmissionId = null,
            DueOn = null,
            ActivityAt = null,
            SkillCount = 0,
            RecordedCount = 0,
        });
    }

    private async Task<IQueryable<ObjectiveInboxWork>> PendingObjectiveWorkAsync(
        bool includeAgreementReturns,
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
                        && (
                            review.Status == ObjectiveReviewStatus.ClaimReturned
                            || (
                                includeAgreementReturns
                                && review.Status == ObjectiveReviewStatus.AgreementReturned
                            )
                        )
                    )
                )
            select new ObjectiveInboxWork
            {
                Objective = objective,
                Roadmap = roadmap,
                Review = review,
            };
    }

    private sealed class ObjectiveInboxWork
    {
        public required Roadmaps.RoadmapObjective Objective { get; init; }
        public required Roadmaps.Roadmap Roadmap { get; init; }
        public required ObjectiveReview Review { get; init; }
    }
}
