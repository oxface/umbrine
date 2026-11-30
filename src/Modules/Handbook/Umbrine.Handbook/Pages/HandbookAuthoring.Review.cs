using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Contracts;

namespace Umbrine.Handbook.Pages;

internal sealed partial class HandbookAuthoring
{
    public async Task<IReadOnlyList<HandbookReviewPublisher>> ListReviewPublishersAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureAllowedAsync(HandbookPermissions.ManageDrafts, cancellationToken);
        var eligible = (
            await readiness.ListReadyAsync(HandbookPermissions.Publish, cancellationToken)
        ).ToHashSet();
        var caller = CurrentUserId;
        return (await members.ListActiveWithRolesAsync(cancellationToken))
            .Where(member => member.UserId != caller && eligible.Contains(member.UserId))
            .Select(member => new HandbookReviewPublisher(
                member.UserId,
                member.DisplayName,
                member.Roles.Select(role => role.Name).ToArray()
            ))
            .ToArray();
    }

    public async Task<HandbookPageDraft> RequestReviewAsync(
        string slug,
        RequestHandbookDraftReview request,
        CancellationToken cancellationToken
    )
    {
        await EnsureAllowedAsync(HandbookPermissions.ManageDrafts, cancellationToken);
        var requester = await ReadCurrentMemberAsync(cancellationToken);
        if (
            request.ReviewerUserId == requester.UserId
            || !await readiness.IsReadyAsync(
                request.ReviewerUserId,
                HandbookPermissions.Publish,
                cancellationToken
            )
            || await members.FindAsync(request.ReviewerUserId, cancellationToken)
                is not { IsActive: true } reviewer
        )
            throw new HandbookValidationException("handbook.review.publisher-unavailable");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var page = await GetTrackedPageAsync(slug, cancellationToken);
        var before = CaptureSnapshot(page);
        page.RequestReview(
            request,
            requester.UserId,
            requester.DisplayName,
            reviewer.DisplayName,
            clock.GetUtcNow()
        );
        await SaveAsync(page, before, "handbook.page-review-requested", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDraft(page);
    }

    public async Task<HandbookPageDraft> ReturnReviewAsync(
        string slug,
        ReturnHandbookDraftReview request,
        CancellationToken cancellationToken
    )
    {
        await EnsureAllowedAsync(HandbookPermissions.Publish, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var page = await GetTrackedPageAsync(slug, cancellationToken);
        var actor = CurrentUserId;
        if (
            page.Review is { State: HandbookDraftReviewState.AwaitingReview } pending
            && pending.Id == request.ReviewId
            && pending.ReviewerUserId != actor
        )
            throw new AccessDeniedException();

        var before = CaptureSnapshot(page);
        page.ReturnReview(request, actor, clock.GetUtcNow());
        await SaveAsync(page, before, "handbook.page-review-returned", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToDraft(page);
    }
}
