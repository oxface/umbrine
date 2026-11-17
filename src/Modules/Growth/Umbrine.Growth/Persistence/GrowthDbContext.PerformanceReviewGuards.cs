using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Experience;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

public sealed partial class GrowthDbContext
{
    private Guid[] ChangedPerformanceReviewIds()
    {
        var participantIds = ChangeTracker
            .Entries<ReviewDraftFindingRow>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(x => x.Entity.ParticipantId)
            .Distinct()
            .ToArray();
        return ChangeTracker
            .Entries()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(x =>
                x.Entity switch
                {
                    PerformanceReview review => review.Id,
                    ReviewStageRow stage => stage.ReviewId,
                    ReviewScopeRow scope => scope.ReviewId,
                    ReviewParticipantRow participant => participant.ReviewId,
                    ReviewConsolidatedFindingRow finding => finding.ReviewId,
                    ReviewSourceRow source => source.ReviewId,
                    ReviewCoverageReportRow report => report.ReviewId,
                    ReviewSubmissionRow submission => submission.ReviewId,
                    ReviewLevelOutcomeRow outcome => outcome.ReviewId,
                    ConfirmedExperienceRow experience => experience.ReviewId,
                    _ => Guid.Empty,
                }
            )
            .Where(x => x != Guid.Empty)
            .Concat(
                ReviewParticipants
                    .AsNoTracking()
                    .IgnoreAutoIncludes()
                    .Where(x => participantIds.Contains(x.Id))
                    .Select(x => x.ReviewId)
            )
            .Distinct()
            .ToArray();
    }

    private IQueryable<PerformanceReview> FinishedPerformanceReviews(Guid[] changed) =>
        PerformanceReviews
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x =>
                changed.Contains(x.Id)
                && (
                    x.State == PerformanceReviewState.Closed
                    || x.State == PerformanceReviewState.Cancelled
                )
            );

    private static void RejectFinishedReviewChanges(bool any)
    {
        if (any)
            throw new InvalidOperationException("Finished performance reviews are immutable.");
    }
}
