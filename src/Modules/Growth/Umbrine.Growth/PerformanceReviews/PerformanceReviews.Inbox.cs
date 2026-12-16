using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    internal async Task<IQueryable<GrowthInboxRow>> PendingInboxWorkAsync(
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await ActorAsync(cancellationToken);
        var ownPersonId = (await people.FindByUserAsync(user, cancellationToken))?.Id;
        var subjectPersonIds = (
            await people.ListSubjectPersonIdsAsync(user, cancellationToken)
        ).ToArray();
        var grants = await permissions.ListMineAsync(cancellationToken);
        var canAssessSelf = grants.Contains(ContributionPermission(employee: true));
        var canAssessOthers = grants.Contains(ContributionPermission(employee: false));
        var reviews = db.PerformanceReviews.AsNoTracking().IgnoreAutoIncludes();

        // Match AdmitAsync: a formerly linked account never assesses the person.
        var mine =
            from review in reviews
            from participant in review.Participants
            from stage in review.Stages
            where
                participant.UserId == user
                && stage.Key == participant.StageKey
                && (
                    review.PersonId == ownPersonId
                        ? canAssessSelf
                            && participant.IsSelfAssessment
                            && !review.EmployeePreparationPrivate
                        : canAssessOthers
                            && !participant.IsSelfAssessment
                            && !subjectPersonIds.Contains(review.PersonId)
                )
            select new ContributionWork
            {
                Review = review,
                Participant = participant,
                Stage = stage,
            };

        return mine.Where(PendingContribution)
            .Select(work => new GrowthInboxRow
            {
                Id = work.Participant.Id,
                Action = GrowthInboxAction.AssessPerformance,
                PersonId = work.Review.PersonId,
                Title = work.Review.Title,
                ObjectiveSlug = null,
                ReviewId = work.Review.Id,
                DisplayName = work.Review.PersonName,
                StageName = work.Stage.Name,
                NeedsRevision = work.Participant.NeedsRevision,
                SubmissionId = work.Participant.SubmissionId,
                DueOn = work.Review.DueOn,
                ActivityAt = work.Participant.ActionableAt
                    ?? db.ReviewEvents.AsNoTracking()
                        .Where(reviewEvent =>
                            reviewEvent.OrganizationId == work.Review.OrganizationId
                            && reviewEvent.ReviewId == work.Review.Id
                            && (
                                reviewEvent.Action == "review.initiated"
                                || (
                                    work.Participant.NeedsRevision
                                    && reviewEvent.Action == "review.work-returned"
                                    && reviewEvent.ParticipantIds.Contains(work.Participant.Id)
                                )
                            )
                        )
                        .Select(reviewEvent => (DateTimeOffset?)reviewEvent.OccurredAt)
                        .Max()
                    ?? work.Review.CreatedAt,
                SkillCount = work.Review.Skills.Count(s =>
                    work.Participant.RequestedSkills.Length == 0
                    || work.Participant.RequestedSkills.Contains(s.SkillSlug)
                ),
                RecordedCount = work.Participant.NeedsRevision
                    ? 0
                    : work.Participant.Findings.Count(f =>
                        f.Outcome == ReviewFindingOutcome.NotAssessed
                        || (f.Outcome != ReviewFindingOutcome.Demonstrated || f.LevelKey != null)
                            && f.Narrative.Trim() != ""
                    ),
            });
    }
}
