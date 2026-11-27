using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Mentoring;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews
{
    async Task<PagedResult<ObjectiveReviewSummary>> IMyObjectiveReviewWork.ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var canOwn = await permissions.IsAllowedAsync(
            GrowthPermissions.ManageOwnRoadmap,
            cancellationToken
        );
        var canApprove = await permissions.IsAllowedAsync(
            GrowthPermissions.ApproveAssignedObjectives,
            cancellationToken
        );
        if (!canOwn && !canApprove)
            throw new AccessDeniedException();
        var actor = await ActorAsync(cancellationToken);
        var needle = MentoringAssignments.Search(search);
        var directory = await people.ListAsync(cancellationToken);
        var assigned = AssignedRoadmaps(actor.UserId, actor.PersonId);
        var rows = await (
            from objective in db.RoadmapObjectives.AsNoTracking()
            join roadmap in db.Roadmaps.AsNoTracking() on objective.RoadmapId equals roadmap.Id
            join currentReview in db.ObjectiveReviews.AsNoTracking()
                on objective.Id equals currentReview.ObjectiveId
                into reviews
            from review in reviews.DefaultIfEmpty()
            where
                (canApprove && assigned.Any(x => x.Id == roadmap.Id))
                || (
                    canOwn
                    && roadmap.PersonId == actor.PersonId
                    && review != null
                    && objective.PendingCancellationId == null
                    && (
                        review.Status == ObjectiveReviewStatus.ClaimReturned
                        || review.Status == ObjectiveReviewStatus.AgreementReturned
                    )
                )
            orderby objective.Id
            select new
            {
                roadmap.PersonId,
                roadmap.State,
                Objective = objective,
                Status = objective.PendingCancellationId != null
                    ? ObjectiveReviewStatus.CancellationPending
                : review == null ? ObjectiveReviewStatus.Draft
                : review.Status,
            }
        ).ToArrayAsync(cancellationToken);
        var items = rows.Select(x => new
            {
                Row = x,
                Person = directory.SingleOrDefault(p => p.Id == x.PersonId),
            })
            .Where(x =>
                x.Person is not null
                && (
                    MentoringAssignments.Matches(x.Row.Objective.Content.Title, needle)
                    || MentoringAssignments.Matches(x.Person.DisplayName, needle)
                )
            )
            .Select(x => new ObjectiveReviewSummary(
                x.Person!.Slug,
                x.Person.DisplayName,
                x.Row.Objective.Slug,
                x.Row.Objective.Content.Title,
                x.Row.Status,
                x.Row.State == RoadmapState.Active
                    && (
                        x.Row.PersonId == actor.PersonId
                        || x.Row.Status
                            is ObjectiveReviewStatus.AgreementPending
                                or ObjectiveReviewStatus.ClaimPending
                                or ObjectiveReviewStatus.CancellationPending
                    ),
                x.Row.PersonId == actor.PersonId,
                x.Row.Objective.RoadmapId
            ))
            .ToArray();
        return new(
            items.Skip(offset).Take(page.PageSize).ToArray(),
            page.PageIndex,
            page.PageSize,
            items.Length
        );
    }
}
