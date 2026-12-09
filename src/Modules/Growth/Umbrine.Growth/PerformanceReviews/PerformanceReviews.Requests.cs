using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<MyPerformanceReviewRequests> ListOwnAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await ActorAsync(cancellationToken);
        var person = await people.FindByUserAsync(user, cancellationToken);
        if (person is null)
            return new(false, false, new([], page.PageIndex, page.PageSize, 0));

        var pending = await HasOpenRequestAsync(person.Id, cancellationToken);
        var own = db.PerformanceReviewRequests.Where(x =>
            x.PersonId == person.Id && x.RequestedBy == user
        );
        return new(
            person.IsAvailable,
            pending,
            await ListRequestsAsync(own, page, includePreparationLink: false, cancellationToken)
        );
    }

    public async Task<PerformanceReviewRequestSummary> SubmitAsync(
        SubmitPerformanceReviewRequest request,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await ActorAsync(cancellationToken);
        var person = await people.FindByUserAsync(user, cancellationToken);
        if (person is not { IsAvailable: true })
            throw new AccessDeniedException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var lockKey = $"performance-review-request:{db.RequiredOrganization:D}:{person.Id:D}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
            cancellationToken
        );
        if (await HasOpenRequestAsync(person.Id, cancellationToken))
            throw new GrowthValidationException("growth.review-request.already-open");

        var row = new PerformanceReviewRequest(
            db.RequiredOrganization,
            person.Id,
            user,
            person.DisplayName,
            request.Note,
            clock.GetUtcNow()
        );
        db.PerformanceReviewRequests.Add(row);
        StageRequestEvent(row, "review-request.submitted");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RequestSummary(row);
    }

    public async Task<PerformanceReviewRequestSummary> WithdrawAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await ActorAsync(cancellationToken);
        var person = await people.FindByUserAsync(user, cancellationToken);
        if (person is null)
            throw new AccessDeniedException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockRequestAsync(id, cancellationToken);
        if (row.PersonId != person.Id || row.RequestedBy != user)
            throw new GrowthNotFoundException();

        row.Withdraw();
        StageRequestEvent(row, "review-request.withdrawn");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RequestSummary(row);
    }

    public async Task<PagedResult<PerformanceReviewRequestSummary>> ListAssignedAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        var assigned = (
            await responsibilities.ListResponsiblePersonIdsAsync(user, cancellationToken)
        ).ToArray();
        var actorPerson = (await people.FindByUserAsync(user, cancellationToken))?.Id;
        var query = db.PerformanceReviewRequests.Where(x =>
            assigned.Contains(x.PersonId) && x.RequestedBy != user && x.PersonId != actorPerson
        );
        return await ListRequestsAsync(
            query,
            page,
            includePreparationLink: true,
            cancellationToken
        );
    }

    public async Task<Guid> PrepareRequestedReviewAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var (user, name) = await RequireReviewPreparerAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockRequestAsync(id, cancellationToken);
        await RequireRequestAssignmentAsync(row, user, cancellationToken);
        if (row.ReviewId is { } existingId)
            return existingId;

        var person = (await people.ListAsync(cancellationToken)).SingleOrDefault(x =>
            x.Id == row.PersonId && x.IsAvailable
        ) ?? throw new GrowthValidationException("growth.review.person-unavailable");
        await LockReviewPersonAsync(person.Id, cancellationToken);
        var open = await db
            .PerformanceReviews.IgnoreAutoIncludes()
            .AsNoTracking()
            .Where(x =>
                x.PersonId == person.Id
                && x.State != PerformanceReviewState.Closed
                && x.State != PerformanceReviewState.Cancelled
            )
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.State })
            .ToArrayAsync(cancellationToken);
        if (open.Any(x => x.State != PerformanceReviewState.Draft))
            throw new GrowthValidationException("growth.review.already-active");

        if (open.FirstOrDefault() is { } draft)
        {
            row.AttachPreparation(draft.Id);
            StageRequestEvent(row, "review-request.preparation-started");
            PublishRequestNotice(row, GrowthNotificationKind.ReviewRequestInPreparation);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return draft.Id;
        }

        var reviewId = Guid.CreateVersion7(clock.GetUtcNow());
        row.AttachPreparation(reviewId);
        var review = await StagePreparationAsync(reviewId, person, user, name, cancellationToken);
        review.EmployeePreparationPrivate = true;
        StageRequestEvent(row, "review-request.preparation-started");
        PublishRequestNotice(row, GrowthNotificationKind.ReviewRequestInPreparation);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return review.Id;
    }

    public async Task<PerformanceReviewRequestSummary> DeclineAsync(
        Guid id,
        DeclinePerformanceReviewRequest request,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await RequireReviewPreparerAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockRequestAsync(id, cancellationToken);
        await RequireRequestAssignmentAsync(row, user, cancellationToken);
        row.Decline(request.Reason);
        StageRequestEvent(row, "review-request.declined");
        PublishRequestNotice(row, GrowthNotificationKind.ReviewRequestDeclined);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return RequestSummary(row);
    }

    private async Task<(Guid Id, string Name)> RequireReviewPreparerAsync(
        CancellationToken cancellationToken
    )
    {
        var actor = await ActorAsync(cancellationToken);
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Prepare,
                cancellationToken
            )
        )
            throw new AccessDeniedException();

        return actor;
    }

    private async Task RequireRequestAssignmentAsync(
        PerformanceReviewRequest request,
        Guid actor,
        CancellationToken cancellationToken
    )
    {
        if (
            request.RequestedBy == actor
            || (await people.FindByUserAsync(actor, cancellationToken))?.Id == request.PersonId
            || !await responsibilities.IsResponsibleHrAsync(
                request.PersonId,
                actor,
                cancellationToken
            )
        )
            throw new GrowthNotFoundException();
    }

    private async Task<PerformanceReviewRequest> LockRequestAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM growth.performance_review_requests WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} FOR UPDATE",
            cancellationToken
        );
        var tracked = db.PerformanceReviewRequests.Local.SingleOrDefault(x => x.Id == id);
        if (tracked is not null)
            db.Entry(tracked).State = EntityState.Detached;

        return await db.PerformanceReviewRequests.SingleOrDefaultAsync(
            x => x.Id == id,
            cancellationToken
        ) ?? throw new GrowthNotFoundException();
    }

    private Task<bool> HasOpenRequestAsync(Guid personId, CancellationToken cancellationToken) =>
        db.PerformanceReviewRequests.AnyAsync(
            x =>
                x.PersonId == personId
                && (
                    x.Status == PerformanceReviewRequestStatus.AwaitingHr
                    || (
                        x.Review != null
                        && x.Review.State != PerformanceReviewState.Closed
                        && x.Review.State != PerformanceReviewState.Cancelled
                    )
                ),
            cancellationToken
        );

    private static async Task<PagedResult<PerformanceReviewRequestSummary>> ListRequestsAsync(
        IQueryable<PerformanceReviewRequest> query,
        PageRequest page,
        bool includePreparationLink,
        CancellationToken cancellationToken
    )
    {
        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.Status == PerformanceReviewRequestStatus.AwaitingHr)
            .ThenByDescending(x => x.RequestedAt)
            .ThenByDescending(x => x.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(x => new
            {
                Request = x,
                ReviewState = x.Review == null ? (PerformanceReviewState?)null : x.Review.State,
            })
            .ToArrayAsync(cancellationToken);

        return new(
            items
                .Select(x => RequestSummary(x.Request, x.ReviewState, includePreparationLink))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            await query.CountAsync(cancellationToken)
        );
    }

    private static PerformanceReviewRequestSummary RequestSummary(
        PerformanceReviewRequest row,
        PerformanceReviewState? reviewState = null,
        bool includePreparationLink = false
    ) =>
        new(
            row.Id,
            row.EmployeeName,
            row.Note,
            row.RequestedAt,
            reviewState switch
            {
                null or PerformanceReviewState.Draft => row.Status,
                PerformanceReviewState.Closed => PerformanceReviewRequestStatus.Completed,
                PerformanceReviewState.Cancelled => PerformanceReviewRequestStatus.ReviewCancelled,
                _ => PerformanceReviewRequestStatus.InReview,
            },
            row.DecisionReason,
            includePreparationLink && reviewState == PerformanceReviewState.Draft
                ? row.ReviewId
                : null
        );

    private void StageRequestEvent(PerformanceReviewRequest row, string action) =>
        audit.Stage(
            "performance-review-request",
            row.Id,
            row.Version,
            action,
            new
            {
                row.PersonId,
                row.Status,
                row.ReviewId,
            }
        );
}
