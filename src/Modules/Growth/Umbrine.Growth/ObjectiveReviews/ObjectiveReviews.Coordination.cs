using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews
{
    public async Task<PagedResult<GrowthHistoryEntry>> HistoryAsync(
        string personSlug,
        string objectiveSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await mentoring.RequireCoordinatorAsync(cancellationToken);
        var person = await mentoring.FindPersonAsync(personSlug, cancellationToken);
        var objective = await PersonObjectiveAsync(person.Id, objectiveSlug, cancellationToken);
        return await audit.HistoryAsync(
            "objective-approver",
            objective.Id,
            page,
            cancellationToken
        );
    }

    public async Task<PagedResult<ObjectiveCoordinationSummary>> ListAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await mentoring.RequireCoordinatorAsync(cancellationToken);
        var person = await mentoring.FindPersonAsync(personSlug, cancellationToken);
        var offset = page.Offset;
        var query =
            from objective in db.RoadmapObjectives.AsNoTracking()
            join roadmap in db.Roadmaps.AsNoTracking() on objective.RoadmapId equals roadmap.Id
            where roadmap.PersonId == person.Id && roadmap.State == RoadmapState.Active
            orderby objective.Id
            select objective;
        var count = await query.CountAsync(cancellationToken);
        var objectives = await query
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        var ids = objectives.Select(x => x.Id).ToArray();
        var reviews = await db
            .ObjectiveReviews.AsNoTracking()
            .Where(x => ids.Contains(x.ObjectiveId))
            .ToArrayAsync(cancellationToken);
        var items = new List<ObjectiveCoordinationSummary>();
        foreach (var objective in objectives)
            items.Add(
                await CoordinationAsync(
                    objective.Slug,
                    reviews.SingleOrDefault(x => x.ObjectiveId == objective.Id),
                    cancellationToken
                )
            );
        return new(items, page.PageIndex, page.PageSize, count);
    }

    public async Task<ObjectiveCoordinationSummary> ChangeAsync(
        string personSlug,
        string objectiveSlug,
        ChangeObjectiveApprover request,
        CancellationToken cancellationToken
    )
    {
        await mentoring.RequireCoordinatorAsync(cancellationToken);
        var person = await mentoring.FindPersonAsync(personSlug, cancellationToken);
        var objective = await PersonObjectiveAsync(person.Id, objectiveSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        objective = await ObjectiveWriteLock.AcquireAsync(db, objective, cancellationToken);
        await mentoring.RequireCoordinatorAsync(cancellationToken);
        var review = await ObjectiveWriteLock.ReviewAsync(db, objective.Id, cancellationToken);
        if ((review?.AssignmentVersion ?? 0) != request.ExpectedAssignmentVersion)
            throw new GrowthConflictException();
        var candidate = request.UserId is { } userId
            ? await people.FindByUserAsync(userId, cancellationToken)
            : null;
        if (request.UserId.HasValue && (candidate is null || candidate.Id == person.Id))
            throw new GrowthValidationException("growth.review.approver-unavailable");
        var isNew = review is null;
        if (review is null)
        {
            review = new()
            {
                OrganizationId = db.RequiredOrganization,
                ObjectiveId = objective.Id,
                Status = ObjectiveReviewStatus.Draft,
            };
        }

        if (review.ApproverUserId == request.UserId && review.ApproverPersonId == candidate?.Id)
            return await CoordinationAsync(objectiveSlug, review, cancellationToken);
        if (
            candidate is not null
            && review.Status
                is ObjectiveReviewStatus.AgreementPending
                    or ObjectiveReviewStatus.ClaimPending
            && !await readiness.IsReadyAsync(
                candidate.UserId!.Value,
                GrowthPermissions.ApproveAssignedObjectives,
                cancellationToken
            )
        )
            throw new GrowthValidationException("growth.review.approver-not-ready");
        review.ApproverUserId = request.UserId;
        review.ApproverPersonId = candidate?.Id;
        review.ApproverName = candidate?.DisplayName ?? "";
        review.AssignmentVersion++;
        review.Version++;
        if (isNew)
            db.ObjectiveReviews.Add(review);
        var result = await CoordinationAsync(objectiveSlug, review, cancellationToken);
        audit.Stage(
            "objective-approver",
            objective.Id,
            review.AssignmentVersion,
            "objective-approver.changed",
            result
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GrowthConflictException();
        }

        return result;
    }

    private async Task<ObjectiveCoordinationSummary> CoordinationAsync(
        string slug,
        ObjectiveReview? review,
        CancellationToken cancellationToken
    ) =>
        new(
            slug,
            review?.AssignmentVersion ?? 0,
            await ApproverAsync(review, cancellationToken),
            review?.Status ?? ObjectiveReviewStatus.Draft
        );
}
