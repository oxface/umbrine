using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    private static TimeEntry ToOwnEntry(TimeEntryRecord entry) => ToEntry(entry, entry.History);

    private static TimeEntry ToReviewedEntry(TimeEntryRecord entry) =>
        ToEntry(
            entry,
            entry.History.Where(item =>
                item.Action != WorkEntryAction.DraftSaved
                && item.Action != WorkEntryAction.ClarificationSaved
                && item.Details.Attribution.ProjectId == entry.Details.Attribution.ProjectId
            )
        );

    private static TimeEntry ToEntry(
        TimeEntryRecord entry,
        IEnumerable<TimeEntryHistoryRecord> history
    )
    {
        var ordered = history.OrderBy(item => item.Position).ToArray();
        return new(
            entry.Id,
            entry.PersonId,
            entry.PersonName,
            entry.Details.WorkDate,
            entry.Details.Attribution.ProjectId,
            entry.Details.Attribution.ProjectName,
            entry.Details.Attribution.ArticleId,
            entry.Details.Attribution.ArticleName,
            entry.Details.Hours,
            entry.Details.IsProvisional,
            entry.ConfirmedAt,
            entry.Status,
            entry.Version,
            ordered.Select(ToHistory).ToArray(),
            Adjustment: entry.Details.OriginalEntryId is { } original
                ? new(original, entry.MonthStart, entry.Details.CorrectionReason!)
                : null,
            Reallocation: entry.ReallocationId is { } reallocation
                ? new(
                    reallocation,
                    WorkEntry.HasCurrentReallocationPartApprovalIn(
                        entry.Status,
                        ordered.Select(item => item.Action)
                    )
                )
                : null
        );
    }

    private static TimeEntryHistory ToHistory(TimeEntryHistoryRecord history) =>
        new(
            history.Action,
            history.Details.WorkDate,
            history.Details.Attribution.ProjectId,
            history.Details.Attribution.ProjectName,
            history.Details.Attribution.ArticleId,
            history.Details.Attribution.ArticleName,
            history.Details.Hours,
            history.Details.IsProvisional,
            history.ActorUserId,
            history.ActedAt,
            history.ReturnReason,
            history.Details.CorrectionReason,
            history.Clarification,
            history.WorkNote
        );
}
