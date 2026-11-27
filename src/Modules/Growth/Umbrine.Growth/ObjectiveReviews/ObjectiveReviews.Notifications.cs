using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews
{
    internal async Task<GrowthNotification[]> CurrentNotificationsAsync(
        CancellationToken cancellationToken
    )
    {
        var pending = await PendingObjectiveWorkAsync(
            includeAgreementReturns: true,
            cancellationToken
        );
        var rows = await pending
            .Where(work => work.Objective.PendingCancellationId == null)
            .OrderBy(work => work.Objective.Id)
            .Select(work => new
            {
                work.Objective.Id,
                work.Objective.Slug,
                work.Objective.Content.Title,
                work.Roadmap.PersonId,
                work.Review.Status,
                OccurrenceId = work.Review.Status == ObjectiveReviewStatus.AgreementPending
                    ? work.Review.AgreementRequestId
                : work.Review.Status == ObjectiveReviewStatus.ClaimPending
                    ? work.Review.CurrentSubmissionId
                : db
                    .ObjectiveReviewRecords.AsNoTracking()
                    .Where(record =>
                        record.ObjectiveId == work.Objective.Id
                        && record.Kind
                            == (
                                work.Review.Status == ObjectiveReviewStatus.AgreementReturned
                                    ? "agreement-decision"
                                    : "claim-decision"
                            )
                    )
                    .OrderByDescending(record => record.RecordedAt)
                    .ThenByDescending(record => record.Id)
                    .Select(record => (Guid?)record.Id)
                    .FirstOrDefault(),
            })
            .ToArrayAsync(cancellationToken);

        if (rows.Length == 0)
            return [];

        var directory = (await people.ListAsync(cancellationToken)).ToDictionary(person =>
            person.Id
        );
        var occurrenceIds = rows.Select(row => row.OccurrenceId).OfType<Guid>().ToArray();
        var recordedAt = await db
            .ObjectiveReviewRecords.AsNoTracking()
            .Where(record => occurrenceIds.Contains(record.Id))
            .ToDictionaryAsync(
                record => record.Id,
                record => (DateTimeOffset?)record.RecordedAt,
                cancellationToken
            );
        return rows.Where(row => row.OccurrenceId.HasValue && directory.ContainsKey(row.PersonId))
            .Select(row => new GrowthNotification(
                new(
                    row.Status switch
                    {
                        ObjectiveReviewStatus.AgreementPending =>
                            GrowthNotificationKind.ObjectiveAgreementRequested,
                        ObjectiveReviewStatus.ClaimPending =>
                            GrowthNotificationKind.ObjectiveClaimSubmitted,
                        ObjectiveReviewStatus.AgreementReturned =>
                            GrowthNotificationKind.ObjectiveAgreementReturned,
                        ObjectiveReviewStatus.ClaimReturned =>
                            GrowthNotificationKind.ObjectiveClaimReturned,
                        _ => throw new InvalidOperationException(
                            "The objective is not awaiting notification."
                        ),
                    },
                    row.Id,
                    row.OccurrenceId!.Value.ToString("N")
                ),
                directory[row.PersonId].DisplayName,
                null,
                null,
                null,
                Objective: new(row.Slug, row.Title),
                ActivityAt: recordedAt.GetValueOrDefault(row.OccurrenceId!.Value)
            ))
            .ToArray();
    }
}
