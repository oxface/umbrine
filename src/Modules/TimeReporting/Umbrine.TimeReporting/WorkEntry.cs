using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record WorkEntry
{
    internal WorkEntry(Guid id, WorkEntryDetails details, ReportingActor author)
    {
        Id = id;
        Details = details;
        History = Array.AsReadOnly<WorkEntryHistory>([
            new(WorkEntryAction.DraftSaved, details, author),
        ]);
    }

    private WorkEntry(
        Guid id,
        WorkEntryDetails details,
        WorkEntryStatus status,
        ReportingActor? provisionalConfirmation,
        WorkEntryHistory[] history
    )
    {
        Id = id;
        Details = details;
        Status = status;
        ProvisionalConfirmation = provisionalConfirmation;
        History = Array.AsReadOnly(history);
    }

    internal static WorkEntry Restore(
        Guid id,
        WorkEntryDetails details,
        WorkEntryStatus status,
        ReportingActor? provisionalConfirmation,
        WorkEntryHistory[] history
    ) => new(id, details, status, provisionalConfirmation, history);

    public Guid Id { get; }
    public WorkEntryDetails Details { get; private init; }
    public WorkEntryStatus Status { get; private init; } = WorkEntryStatus.Draft;
    public ReportingActor? ProvisionalConfirmation { get; private init; }
    public IReadOnlyList<WorkEntryHistory> History { get; private init; }

    internal WorkEntry Revise(
        WorkEntryDetails revised,
        ReportingActor author,
        string? clarification = null
    )
    {
        EnsureSubmittable();
        var note = clarification?.Trim();
        if (string.IsNullOrEmpty(note))
            return Details == revised ? this : RecordRevision(revised, author);

        if (Status != WorkEntryStatus.Returned)
            throw new TimeReportingValidationException(
                "time-reporting.entry.clarification-unavailable"
            );

        if (note.Length > 2000)
            throw new TimeReportingValidationException(
                "time-reporting.entry.clarification-invalid"
            );

        var entry =
            Details == revised
                ? this
                : this with
                {
                    Details = revised,
                    ProvisionalConfirmation = null,
                };
        return entry.Record(WorkEntryAction.ClarificationSaved, author, clarification: note);
    }

    internal WorkEntry RecordRevision(WorkEntryDetails revised, ReportingActor author)
    {
        EnsureSubmittable();
        var entry = this with { Details = revised, ProvisionalConfirmation = null };
        return entry.Record(WorkEntryAction.DraftSaved, author);
    }

    internal WorkEntry RecordReallocationPartApproval(ReportingActor reviewer)
    {
        if (Status != WorkEntryStatus.Submitted || HasCurrentReallocationPartApproval)
            throw new InvalidOperationException(
                "That project review has already been recorded or is unavailable."
            );

        return Record(WorkEntryAction.ReallocationPartApproved, reviewer);
    }

    internal bool HasCurrentReallocationPartApproval =>
        Status == WorkEntryStatus.Submitted
        && History
            .Reverse()
            .TakeWhile(item => item.Action != WorkEntryAction.Submitted)
            .Any(item => item.Action == WorkEntryAction.ReallocationPartApproved);

    internal WorkEntry Submit(DateOnly today, ReportingActor reporter)
    {
        EnsureSubmittable();
        if (Details.WorkDate > today && !Details.IsProvisional)
            throw new TimeReportingValidationException(
                "time-reporting.entry.future-work-provisional"
            );

        var clarification = History
            .Reverse()
            .TakeWhile(item => item.Action != WorkEntryAction.Returned)
            .FirstOrDefault(item =>
                item.Action == WorkEntryAction.ClarificationSaved
                && item.Details.Attribution.ProjectId == Details.Attribution.ProjectId
            )
            ?.Clarification;
        var entry = this with { Status = WorkEntryStatus.Submitted };
        return entry.Record(WorkEntryAction.Submitted, reporter, clarification: clarification);
    }

    internal WorkEntry Approve(ReportingActor reviewer)
    {
        if (Status != WorkEntryStatus.Submitted)
            throw new InvalidOperationException("Only submitted work can be approved.");

        var entry = this with { Status = WorkEntryStatus.Approved };
        return entry.Record(WorkEntryAction.Approved, reviewer);
    }

    internal WorkEntry Return(string reason, ReportingActor reviewer)
    {
        if (Status is not (WorkEntryStatus.Submitted or WorkEntryStatus.Approved))
            throw new InvalidOperationException("Only submitted or approved work can be returned.");

        if (Status == WorkEntryStatus.Approved && Details.OriginalEntryId is not null)
            throw new TimeReportingValidationException(
                "time-reporting.adjustment.already-approved"
            );

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        var entry = this with { Status = WorkEntryStatus.Returned };
        return entry.Record(WorkEntryAction.Returned, reviewer, reason.Trim());
    }

    internal WorkEntry ConfirmUnchangedProvisionalWork(DateOnly today, ReportingActor reporter)
    {
        if (
            Status is not (WorkEntryStatus.Submitted or WorkEntryStatus.Approved)
            || !Details.IsProvisional
            || ProvisionalConfirmation is not null
            || Details.WorkDate > today
        )
            throw new InvalidOperationException(
                "Only submitted provisional work that has occurred can be confirmed."
            );

        var entry = this with { ProvisionalConfirmation = reporter };
        return entry.Record(WorkEntryAction.ProvisionalConfirmed, reporter);
    }

    private void EnsureSubmittable()
    {
        if (Status is not (WorkEntryStatus.Draft or WorkEntryStatus.Returned))
            throw new InvalidOperationException("Only draft or returned work can be changed.");
    }

    private WorkEntry Record(
        WorkEntryAction action,
        ReportingActor actor,
        string? reason = null,
        string? clarification = null
    ) =>
        this with
        {
            History = Array.AsReadOnly<WorkEntryHistory>([
                .. History,
                new(action, Details, actor, reason, clarification),
            ]),
        };
}
