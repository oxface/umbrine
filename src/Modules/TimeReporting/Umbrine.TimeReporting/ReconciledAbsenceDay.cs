using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record ReconciledAbsenceDay(
    DateOnly WorkDate,
    decimal Hours,
    TimeEntryAbsenceSource Source,
    WorkAttribution? Attribution
)
{
    internal static ReconciledAbsenceDay From(ClosedAbsenceReport entry) =>
        new(entry.WorkDate, entry.Hours, entry.Source, entry.Attribution);

    internal (DateOnly Date, TimeEntryAbsenceSource Source, Guid? Project, Guid? Article) Key =>
        (WorkDate, Source, Attribution?.ProjectId, Attribution?.ArticleId);

    internal AbsenceReportingDelta ToDelta() =>
        new(
            WorkDate,
            Hours,
            Source.Category,
            Source.IsPaid,
            Attribution?.ProjectName,
            Attribution?.ArticleName
        );
}
