using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    // Use the same subject, role and grant checks as the operations opened by these notices.
    internal async Task<IReadOnlyList<ReviewNotification>> DecisionNoticesAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var canConsolidate = grants.Contains(PerformanceReviewPermissions.Consolidate);
        var canApprove = grants.Contains(PerformanceReviewPermissions.Approve);
        var canPrepare = grants.Contains(PerformanceReviewPermissions.Prepare);
        var ownPerson = await people.FindByUserAsync(userId, cancellationToken);
        var ownId = ownPerson?.Id;
        var decisions = await db
            .PerformanceReviews.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(row =>
                row.PersonId != ownId
                && (
                    (
                        canConsolidate
                        && row.State == PerformanceReviewState.Consolidating
                        && row.ConsolidatorUserId == userId
                    )
                    || (
                        canApprove
                        && row.State == PerformanceReviewState.AwaitingApproval
                        && row.ApproverUserId == userId
                    )
                )
            )
            .OrderBy(row => row.DueOn == null)
            .ThenBy(row => row.DueOn)
            .ThenBy(row => row.Id)
            .Select(row => new
            {
                row.Id,
                row.PersonName,
                row.DueOn,
                row.State,
                row.DecisionWorkVersion,
            })
            .ToArrayAsync(cancellationToken);
        var notices = decisions
            .Select(row => new ReviewNotification(
                new(
                    row.State == PerformanceReviewState.Consolidating
                        ? ReviewNotificationKind.ConsolidationAssigned
                        : ReviewNotificationKind.ApprovalRequested,
                    row.Id,
                    row.DecisionWorkVersion.ToString(CultureInfo.InvariantCulture)
                ),
                row.PersonName,
                row.DueOn,
                null,
                null,
                ReviewId: row.Id
            ))
            .ToList();

        if (canPrepare)
        {
            var assigned = (
                await responsibilities.ListResponsiblePersonIdsAsync(userId, cancellationToken)
            ).ToArray();
            var pending = await db
                .PerformanceReviewRequests.AsNoTracking()
                .Where(row =>
                    row.Status == PerformanceReviewRequestStatus.AwaitingHr
                    && row.RequestedBy != userId
                    && row.PersonId != ownId
                    && assigned.Contains(row.PersonId)
                )
                .OrderByDescending(row => row.RequestedAt)
                .ThenBy(row => row.Id)
                .Select(row => new { row.Id, row.EmployeeName })
                .ToArrayAsync(cancellationToken);
            notices.AddRange(
                pending.Select(row => new ReviewNotification(
                    new(ReviewNotificationKind.ReviewRequestReceived, row.Id, "1"),
                    row.EmployeeName,
                    null,
                    null,
                    null
                ))
            );
        }

        if (ownPerson is not null)
            notices.AddRange(
                await PublishedNoticesAsync(
                    userId,
                    ownPerson.Id,
                    grants.Contains(GrowthPermissions.ManageOwnRoadmap),
                    cancellationToken
                )
            );

        return notices;
    }

    private async Task<IReadOnlyList<ReviewNotification>> PublishedNoticesAsync(
        Guid userId,
        Guid personId,
        bool canViewResult,
        CancellationToken cancellationToken
    )
    {
        var published = db
            .ReviewNotificationReceipts.AsNoTracking()
            .Where(receipt => receipt.RecipientId == userId && receipt.PublishedAt != null);
        var requestChanges =
            from receipt in published
            join request in db.PerformanceReviewRequests.AsNoTracking()
                on receipt.SubjectId equals request.Id
            where
                request.RequestedBy == userId
                && request.PersonId == personId
                && (
                    receipt.Kind == ReviewNoticeKinds.RequestInPreparation
                    || receipt.Kind == ReviewNoticeKinds.RequestDeclined
                    || receipt.Kind == ReviewNoticeKinds.RequestCancelled
                )
            select new
            {
                receipt.Kind,
                SubjectId = request.Id,
                PersonName = request.EmployeeName,
                receipt.PublishedAt,
            };
        var results =
            from receipt in published
            join review in db.PerformanceReviews.AsNoTracking().IgnoreAutoIncludes()
                on receipt.SubjectId equals review.Id
            where
                receipt.Kind == ReviewNoticeKinds.ResultReleased
                && canViewResult
                && review.PersonId == personId
                && review.State == PerformanceReviewState.Closed
            select new
            {
                receipt.Kind,
                SubjectId = review.Id,
                review.PersonName,
                receipt.PublishedAt,
            };
        var rows = await requestChanges
            .Concat(results)
            .OrderByDescending(row => row.PublishedAt)
            .ThenBy(row => row.SubjectId)
            .ThenBy(row => row.Kind)
            .ToArrayAsync(cancellationToken);
        return rows.Select(row => new ReviewNotification(
                new(ReviewNoticeKinds.PublishedKind(row.Kind), row.SubjectId, "1"),
                row.PersonName,
                null,
                null,
                null,
                ReviewId: row.Kind == ReviewNoticeKinds.ResultReleased ? row.SubjectId : null
            ))
            .ToArray();
    }

    private void PublishRequestNotice(
        PerformanceReviewRequest request,
        ReviewNotificationKind kind
    ) => PublishNotice(request.RequestedBy, kind, request.Id);

    private async Task PublishCancelledRequestNoticeAsync(
        Guid reviewId,
        CancellationToken cancellationToken
    )
    {
        var request = await db
            .PerformanceReviewRequests.AsNoTracking()
            .SingleOrDefaultAsync(row => row.ReviewId == reviewId, cancellationToken);
        if (request is not null)
            PublishRequestNotice(request, ReviewNotificationKind.ReviewRequestCancelled);
    }

    private async Task PublishReviewResultNoticeAsync(
        PerformanceReview review,
        CancellationToken cancellationToken
    )
    {
        var person = (await people.ListAsync(cancellationToken)).SingleOrDefault(item =>
            item.Id == review.PersonId
        );
        if (person is { IsAvailable: true, UserId: { } userId })
            PublishNotice(userId, ReviewNotificationKind.ResultReleased, review.Id);
    }

    // The review operation commits the notice alongside the business state.
    private void PublishNotice(Guid userId, ReviewNotificationKind kind, Guid subjectId) =>
        db.ReviewNotificationReceipts.Add(
            new(
                db.RequiredOrganization,
                userId,
                ReviewNoticeKinds.StorageKind(kind),
                subjectId,
                "1"
            )
            {
                PublishedAt = clock.GetUtcNow(),
            }
        );
}
