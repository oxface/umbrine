using Umbrine.Personnel.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

/// <summary>Owns one closed-month source revision and the accept-or-supersede reporting decision.</summary>
internal sealed class AbsenceReconciliation
{
    private AbsenceReconciliation() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public Guid PersonId { get; private init; }
    public Guid AbsenceId { get; private init; }
    public long SourceVersion { get; private init; }
    public AbsenceReportingCategory Category { get; private init; }
    public DateOnly OriginalMonth { get; private init; }
    public DateOnly ReportingMonth { get; private init; }
    public DateTimeOffset RecordedAt { get; private init; }
    public AbsenceReconciliationStatus Status { get; private set; }
    public ReconciledAbsenceDay[] Before { get; private init; } = [];
    public ReconciledAbsenceDay[] After { get; private set; } = [];
    public DateTimeOffset? ApprovedAt { get; private set; }
    public Guid? ApprovedByUserId { get; private set; }
    public long Version { get; private set; } = 1;

    internal static AbsenceReconciliation? Record(
        ReportingMonthClosure closure,
        ReportableAbsence source,
        DateOnly postingMonth,
        ReconciledAbsenceDay[] before,
        ReconciledAbsenceDay[] after,
        bool confirmProvisional,
        DateTimeOffset now
    )
    {
        var changed = ChangesBetween(before, after).Length > 0;
        if (!changed && !confirmProvisional)
            return null;

        return new()
        {
            OrganizationId = closure.OrganizationId,
            Id = Guid.CreateVersion7(now),
            PersonId = closure.PersonId,
            AbsenceId = source.Id,
            SourceVersion = source.Version,
            Category = AbsenceReporting.CategoryOf(source),
            OriginalMonth = closure.MonthStart,
            ReportingMonth = postingMonth,
            RecordedAt = now,
            Status = changed
                ? AbsenceReconciliationStatus.Pending
                : AbsenceReconciliationStatus.Matched,
            Before = before,
            After = after,
        };
    }

    internal void Supersede()
    {
        if (Status != AbsenceReconciliationStatus.Pending)
            return;

        Status = AbsenceReconciliationStatus.Superseded;
        Version++;
    }

    internal void Approve(
        long expectedVersion,
        IReadOnlyDictionary<AbsenceReportingCategory, WorkAttribution> destinations,
        ReportingActor coordinator
    )
    {
        if (Version != expectedVersion || Status != AbsenceReconciliationStatus.Pending)
            throw new TimeEntryConflictException();

        var mapped = After
            .Select(day =>
                day with
                {
                    Attribution =
                        day.Attribution ?? destinations.GetValueOrDefault(day.Source.Category),
                }
            )
            .ToArray();
        if (mapped.Any(day => day.Attribution is null))
            throw new TimeReportingValidationException(
                "time-reporting.absence-adjustment.mapping-required"
            );

        After = mapped;
        Status = AbsenceReconciliationStatus.Applied;
        ApprovedAt = coordinator.ActedAt;
        ApprovedByUserId = coordinator.UserId;
        Version++;
    }

    internal ReconciledAbsenceDay[] Changes() => ChangesBetween(Before, After);

    internal AbsenceReconciliationProposal ToProposal(string personName) =>
        new(
            Id,
            PersonId,
            personName,
            AbsenceId,
            SourceVersion,
            Category,
            OriginalMonth,
            ReportingMonth,
            Changes().Select(day => day.ToDelta()).ToArray(),
            Status,
            After.Any(day => day.Attribution is null),
            RecordedAt,
            ApprovedAt,
            ApprovedByUserId,
            Version
        );

    internal IEnumerable<TimeEntry> ToEntries(string personName, bool isClosed) =>
        Changes()
            .Select(
                (day, index) =>
                    new TimeEntry(
                        ReportingEntryIdentity.For(Id, index),
                        PersonId,
                        personName,
                        day.WorkDate,
                        day.Attribution?.ProjectId ?? Guid.Empty,
                        day.Attribution?.ProjectName ?? "",
                        day.Attribution?.ArticleId ?? Guid.Empty,
                        day.Attribution?.ArticleName ?? "",
                        day.Hours,
                        false,
                        null,
                        Status == AbsenceReconciliationStatus.Applied
                            ? WorkEntryStatus.AbsenceAdjustmentApplied
                            : WorkEntryStatus.AbsenceAdjustmentPending,
                        Version,
                        [],
                        day.Source,
                        isClosed,
                        new(
                            ReportingEntryIdentity.For(AbsenceId, day.WorkDate.DayNumber),
                            ReportingMonth,
                            ""
                        )
                    )
            );

    private static ReconciledAbsenceDay[] ChangesBetween(
        ReconciledAbsenceDay[] before,
        ReconciledAbsenceDay[] after
    ) =>
        before
            .Select(day => day with { Hours = -day.Hours })
            .Concat(after)
            .GroupBy(day => day.Key)
            .Select(group => group.Last() with { Hours = group.Sum(day => day.Hours) })
            .Where(day => day.Hours != 0)
            .OrderBy(day => day.WorkDate)
            .ThenBy(day => day.Hours)
            .ThenBy(day => day.Source.Category)
            .ToArray();
}
