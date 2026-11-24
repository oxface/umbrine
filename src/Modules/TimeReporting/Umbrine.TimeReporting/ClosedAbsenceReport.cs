using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record ClosedAbsenceReport(
    Guid Id,
    DateOnly WorkDate,
    WorkAttribution Attribution,
    decimal Hours,
    bool IsProvisional,
    WorkEntryStatus Status,
    long SourceVersion,
    TimeEntryAbsenceSource Source
)
{
    public static ClosedAbsenceReport Capture(TimeEntry entry, bool countPendingLeave) =>
        new(
            entry.Id,
            entry.WorkDate,
            new(entry.ProjectId, entry.ArticleId, entry.ProjectName, entry.ArticleName),
            entry.Hours,
            entry.IsProvisional
                || (countPendingLeave && entry.Status == WorkEntryStatus.LeavePending),
            entry.Status,
            entry.Version,
            entry.AbsenceSource!
        );

    public TimeEntry ToEntry(Guid personId, string personName) =>
        new(
            Id,
            personId,
            personName,
            WorkDate,
            Attribution.ProjectId,
            Attribution.ProjectName,
            Attribution.ArticleId,
            Attribution.ArticleName,
            Hours,
            IsProvisional,
            null,
            Status,
            SourceVersion,
            [],
            Source,
            IsInClosedMonth: true
        );
}
