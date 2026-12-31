using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    // Use the same subject, role and grant checks as the operations opened by these notices.
    internal async Task<IReadOnlyList<GrowthNotification>> DecisionNoticesAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var canConsolidate = grants.Contains(PerformanceReviewPermissions.Consolidate);
        var canApprove = grants.Contains(PerformanceReviewPermissions.Approve);
        var canPrepare = grants.Contains(PerformanceReviewPermissions.Prepare);
        var ownPerson = await people.FindByUserAsync(userId, cancellationToken);
        var subjectPersonIds = (
            await people.ListSubjectPersonIdsAsync(userId, cancellationToken)
        ).ToArray();
        var decisions = await db
            .PerformanceReviews.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(row =>
                !subjectPersonIds.Contains(row.PersonId)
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
                ActivityAt = db.ReviewEvents.AsNoTracking()
                    .Where(reviewEvent =>
                        reviewEvent.ReviewId == row.Id
                        && (
                            reviewEvent.Action == "review.responsibilities-changed"
                            || (
                                row.State == PerformanceReviewState.AwaitingApproval
                                    ? reviewEvent.Action == "review.approval-requested"
                                    : reviewEvent.Action == "review.contribution-submitted"
                                        || reviewEvent.Action == "review.participant-removed"
                                        || reviewEvent.Action == "review.consolidation-returned"
                                        || reviewEvent.Action == "review.sources-included"
                                        || reviewEvent.Action == "review.scope-changed"
                            )
                        )
                    )
                    .Select(reviewEvent => (DateTimeOffset?)reviewEvent.OccurredAt)
                    .Max()
                    ?? row.CreatedAt,
            })
            .ToArrayAsync(cancellationToken);
        var notices = decisions
            .Select(row => new GrowthNotification(
                new(
                    row.State == PerformanceReviewState.Consolidating
                        ? GrowthNotificationKind.ConsolidationAssigned
                        : GrowthNotificationKind.ApprovalRequested,
                    row.Id,
                    row.DecisionWorkVersion.ToString(CultureInfo.InvariantCulture)
                ),
                row.PersonName,
                row.DueOn,
                null,
                null,
                ReviewId: row.Id,
                ActivityAt: row.ActivityAt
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
                    && assigned.Contains(row.PersonId)
                )
                .OrderByDescending(row => row.RequestedAt)
                .ThenBy(row => row.Id)
                .Select(row => new
                {
                    row.Id,
                    row.EmployeeName,
                    row.RequestedAt,
                })
                .ToArrayAsync(cancellationToken);
            notices.AddRange(
                pending.Select(row => new GrowthNotification(
                    new(GrowthNotificationKind.ReviewRequestReceived, row.Id, "1"),
                    row.EmployeeName,
                    null,
                    null,
                    null,
                    ActivityAt: row.RequestedAt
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

    private async Task<IReadOnlyList<GrowthNotification>> PublishedNoticesAsync(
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
                    receipt.Kind == GrowthNoticeKinds.RequestInPreparation
                    || receipt.Kind == GrowthNoticeKinds.RequestDeclined
                    || receipt.Kind == GrowthNoticeKinds.RequestCancelled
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
                receipt.Kind == GrowthNoticeKinds.ResultReleased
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
        return rows.Select(row => new GrowthNotification(
                new(GrowthNoticeKinds.PublishedKind(row.Kind), row.SubjectId, "1"),
                row.PersonName,
                null,
                null,
                null,
                ReviewId: row.Kind == GrowthNoticeKinds.ResultReleased ? row.SubjectId : null,
                ActivityAt: row.PublishedAt
            ))
            .ToArray();
    }

    private void PublishRequestNotice(
        PerformanceReviewRequest request,
        GrowthNotificationKind kind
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
            PublishRequestNotice(request, GrowthNotificationKind.ReviewRequestCancelled);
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
            PublishNotice(userId, GrowthNotificationKind.ResultReleased, review.Id);
    }

    // The review operation commits the notice alongside the business state.
    private void PublishNotice(Guid userId, GrowthNotificationKind kind, Guid subjectId) =>
        db.ReviewNotificationReceipts.Add(
            new(
                db.RequiredOrganization,
                userId,
                GrowthNoticeKinds.StorageKind(kind),
                subjectId,
                "1"
            )
            {
                PublishedAt = clock.GetUtcNow(),
            }
        );
}
