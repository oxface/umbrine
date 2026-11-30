using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

/// <summary>
/// Owns ordinary reported work and its closure for one person and month. Callers establish
/// current authority, project/article eligibility, and organization-local dates before applying
/// changes. Persist an entry change and its history together with any related closure safeguard.
/// </summary>
internal sealed class PersonReportingMonth
{
    private readonly Dictionary<Guid, WorkEntry> _entries = [];

    public PersonReportingMonth(Guid organizationId, Guid personId, ReportingMonth month)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(organizationId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(personId, Guid.Empty);

        OrganizationId = organizationId;
        PersonId = personId;
        Month = month;
    }

    internal PersonReportingMonth(
        Guid organizationId,
        Guid personId,
        ReportingMonth month,
        IEnumerable<WorkEntry> entries,
        ReportingActor? closure = null
    )
        : this(organizationId, personId, month)
    {
        Closure = closure;
        foreach (var entry in entries)
            _entries.Add(entry.Id, entry);
    }

    public Guid OrganizationId { get; }
    public Guid PersonId { get; }
    public ReportingMonth Month { get; }
    public ReportingActor? Closure { get; private set; }
    public IReadOnlyCollection<WorkEntry> Entries => _entries.Values;

    public void RecordDraft(
        Guid entryId,
        WorkEntryDetails details,
        ReportingActor reporter,
        string? workNote = null
    )
    {
        EnsureOpen();
        EnsureEntryBelongsToMonth(details);
        ArgumentOutOfRangeException.ThrowIfEqual(entryId, Guid.Empty);
        if (!_entries.TryAdd(entryId, new(entryId, details, reporter, workNote)))
            throw new InvalidOperationException("An entry with that identity already exists.");
    }

    public void ReviseDraft(
        Guid entryId,
        WorkEntryDetails details,
        ReportingActor reporter,
        string? clarification = null,
        string? workNote = null
    )
    {
        EnsureOpen();
        EnsureEntryBelongsToMonth(details);

        var entry = GetEntry(entryId);
        if (
            entry.Details.OriginalEntryId != details.OriginalEntryId
            || (
                details.OriginalEntryId is not null
                && (
                    entry.Details.WorkDate != details.WorkDate
                    || entry.Details.Attribution != details.Attribution
                )
            )
        )
            throw new InvalidOperationException("An adjustment must retain its original work.");

        _entries[entryId] = entry.Revise(details, reporter, clarification, workNote);
    }

    /// <summary>Discards an unused draft. The caller must authorize the reporter for this person.</summary>
    public void DiscardDraft(Guid entryId)
    {
        EnsureOpen();
        if (GetEntry(entryId).Status != WorkEntryStatus.Draft)
            throw new InvalidOperationException(
                "Only work that has never been submitted can be discarded."
            );

        _entries.Remove(entryId);
    }

    /// <summary>Submits selected entries using the current date in the organization’s working calendar.</summary>
    public void SubmitEntries(
        IReadOnlyCollection<Guid> entryIds,
        DateOnly today,
        ReportingActor reporter
    )
    {
        EnsureOpen();
        var submitted = GetSelection(entryIds)
            .Select(entry => entry.Submit(today, reporter))
            .ToArray();
        foreach (var entry in submitted)
            _entries[entry.Id] = entry;
    }

    public WorkEntry ApproveEntry(Guid entryId, ReportingActor reviewer)
    {
        EnsureOpen();
        var approved = GetEntry(entryId).Approve(reviewer);
        _entries[entryId] = approved;
        return approved;
    }

    public void ReturnEntry(Guid entryId, string reason, ReportingActor reviewer)
    {
        EnsureOpen();
        _entries[entryId] = GetEntry(entryId).Return(reason, reviewer);
    }

    public void ConfirmUnchangedProvisionalWork(
        IReadOnlyCollection<Guid> entryIds,
        DateOnly today,
        ReportingActor reporter
    )
    {
        var confirmed = GetSelection(entryIds)
            .Select(entry => entry.ConfirmUnchangedProvisionalWork(today, reporter))
            .ToArray();
        foreach (var entry in confirmed)
            _entries[entry.Id] = entry;
    }

    public void Close(
        MonthlyClosureFacts facts,
        ReportingActor coordinator,
        bool countPendingLeave = false
    )
    {
        EnsureOpen();
        var readiness = Assess(facts);
        if (readiness.HasIncompleteReviews)
            throw new InvalidOperationException("Reporting reviews remain incomplete.");
        if (readiness.HasPendingOvertime)
            throw new InvalidOperationException("Overtime decisions remain incomplete.");

        var provisionalLeave = countPendingLeave ? readiness.PendingLeaveHours : 0;
        var accounted =
            readiness.ApprovedWorkHours + readiness.AcceptedAbsenceHours + provisionalLeave;
        if (readiness.HasUnmappedAbsence || accounted < readiness.ExpectedHours)
            throw new InvalidOperationException("Reported work and absence do not cover capacity.");

        Closure = coordinator;
    }

    public ReportingMonthReadiness Assess(MonthlyClosureFacts facts) =>
        new(
            facts.ExpectedHours,
            _entries
                .Values.Where(entry =>
                    entry.Status == WorkEntryStatus.Approved
                    && entry.Details.OriginalEntryId == null
                )
                .Sum(entry => entry.Details.Hours),
            facts.AcceptedAbsenceHours,
            facts.PendingLeaveHours,
            facts.HasUnmappedAbsence,
            !facts.OtherRequiredReviewsComplete
                || _entries.Values.Any(entry => entry.Status != WorkEntryStatus.Approved),
            !facts.RequiredOvertimeDecisionsComplete
        );

    public PriorPeriodAdjustmentReference ReferenceClosedWork(
        Guid entryId,
        PersonReportingMonth adjustmentPeriod
    )
    {
        if (
            Closure is null
            || OrganizationId != adjustmentPeriod.OrganizationId
            || PersonId != adjustmentPeriod.PersonId
        )
            throw new InvalidOperationException(
                "An adjustment requires closed work and a later open month for the same person."
            );

        adjustmentPeriod.EnsureOpen();

        var entry = GetEntry(entryId);
        if (entry.Status != WorkEntryStatus.Approved || entry.Details.OriginalEntryId is not null)
            throw new InvalidOperationException(
                "An adjustment requires an original approved entry."
            );

        return new(entryId, entry.Details.WorkDate, adjustmentPeriod.Month);
    }

    internal static void EnsureValidCorrectedHours(
        decimal originalHours,
        decimal appliedHours,
        decimal delta
    )
    {
        if (originalHours + appliedHours + delta is < 0 or > 24)
            throw new TimeReportingValidationException(
                "time-reporting.adjustment.corrected-hours-invalid"
            );
    }

    private void EnsureOpen()
    {
        if (Closure is not null)
            throw new InvalidOperationException("The reporting month is closed.");
    }

    private void EnsureEntryBelongsToMonth(WorkEntryDetails details)
    {
        if (
            details.OriginalEntryId is not null
                ? details.WorkDate >= Month.FirstDate
                : !Month.Contains(details.WorkDate)
        )
            throw new ArgumentOutOfRangeException(
                nameof(details),
                "Reported work belongs to this month and adjustments belong to an earlier month."
            );
    }

    private WorkEntry GetEntry(Guid entryId) =>
        _entries.TryGetValue(entryId, out var entry)
            ? entry
            : throw new KeyNotFoundException("The reporting month does not contain that entry.");

    private WorkEntry[] GetSelection(IReadOnlyCollection<Guid> entryIds)
    {
        if (entryIds.Count == 0)
            throw new ArgumentException("Select at least one work entry.", nameof(entryIds));

        return entryIds.Distinct().Select(GetEntry).ToArray();
    }
}
