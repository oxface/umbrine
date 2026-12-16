namespace Umbrine.TimeReporting.Contracts;

public sealed record TimeReportingArticle(Guid Id, string Name);

public sealed record TimeReportingProject(
    Guid Id,
    string Name,
    IReadOnlyList<TimeReportingArticle> Articles,
    TimeEntryReviewRoute? ReviewRoute = null
);

public sealed record TimeEntryReviewRoute(
    string? PrimaryReviewerName,
    string? SubstituteReviewerName
);

public sealed record TimeReportingMonth(
    DateOnly Month,
    DateOnly Today,
    Guid? PersonId,
    bool IsReviewer,
    IReadOnlyList<TimeEntry> Entries,
    bool HasUnmappedAbsence = false,
    bool IsOvertimeApprover = false,
    ReportingMonthClosing? Closing = null
);

public sealed record TimeEntry(
    Guid Id,
    Guid PersonId,
    string PersonName,
    DateOnly WorkDate,
    Guid ProjectId,
    string ProjectName,
    Guid ArticleId,
    string ArticleName,
    decimal Hours,
    bool IsProvisional,
    DateTimeOffset? ConfirmedAt,
    WorkEntryStatus Status,
    long Version,
    IReadOnlyList<TimeEntryHistory> History,
    TimeEntryAbsenceSource? AbsenceSource = null,
    bool IsInClosedMonth = false,
    TimeEntryAdjustment? Adjustment = null,
    TimeEntryReallocation? Reallocation = null,
    TimeEntryReviewRoute? ReviewRoute = null,
    bool AwaitsReviewerDesignation = false
);

public sealed record TimeEntryHistory(
    WorkEntryAction Action,
    DateOnly WorkDate,
    Guid ProjectId,
    string ProjectName,
    Guid ArticleId,
    string ArticleName,
    decimal Hours,
    bool IsProvisional,
    Guid ActorUserId,
    DateTimeOffset ActedAt,
    string? ReturnReason,
    string? CorrectionReason = null,
    string? Clarification = null,
    string? WorkNote = null
);

public sealed record CreateTimeEntry(
    DateOnly WorkDate,
    Guid ProjectId,
    Guid ArticleId,
    decimal Hours,
    bool IsProvisional,
    string? WorkNote = null
);

public sealed record ReviseTimeEntry(
    DateOnly WorkDate,
    Guid ProjectId,
    Guid ArticleId,
    decimal Hours,
    bool IsProvisional,
    long ExpectedVersion,
    string? Clarification = null,
    string? WorkNote = null
);

public sealed record TimeEntryVersion(Guid EntryId, long ExpectedVersion);

public sealed record TimeEntryBatch(TimeEntryVersion[] Entries);

public sealed record ApproveTimeEntry(long ExpectedVersion);

public sealed record ReturnTimeEntry(string Reason, long ExpectedVersion);

/// <summary>Own reported work and designated project review in the current organization.</summary>
public interface ITimeReporting
{
    /// <summary>Returns the caller's month, defaulting to the current month in the organization's time zone.</summary>
    Task<TimeReportingMonth> GetMyMonthAsync(DateOnly? month, CancellationToken cancellationToken);

    /// <summary>Lists only projects and articles available to the caller on that work date.</summary>
    Task<IReadOnlyList<TimeReportingProject>> ListMyWorkOptionsAsync(
        DateOnly workDate,
        CancellationToken cancellationToken
    );

    /// <summary>Records a draft for the caller's linked Personnel record.</summary>
    /// <remarks>An optional work note stays private until the first submission.</remarks>
    Task<TimeEntry> CreateDraftAsync(
        DateOnly month,
        CreateTimeEntry request,
        CancellationToken cancellationToken
    );

    /// <summary>Revises the caller's draft or returned entry at the expected version.</summary>
    /// <remarks>An omitted work note keeps the draft note for the same project and a blank note clears it.
    /// A separate clarification can be saved for returned work and is shared on resubmission.</remarks>
    Task<TimeEntry> ReviseDraftAsync(
        DateOnly month,
        Guid entryId,
        ReviseTimeEntry request,
        CancellationToken cancellationToken
    );

    /// <summary>Records a signed draft correction against the caller's approved work in a closed month.</summary>
    Task<TimeEntry> CreateAdjustmentAsync(
        DateOnly month,
        CreateHoursAdjustment request,
        CancellationToken cancellationToken
    );

    /// <summary>Revises the signed hours and reason of a draft or returned correction.</summary>
    Task<TimeEntry> ReviseAdjustmentAsync(
        DateOnly month,
        Guid entryId,
        ReviseHoursAdjustment request,
        CancellationToken cancellationToken
    );

    /// <summary>Creates a linked reduction and increase against owned work in a closed month.</summary>
    Task<IReadOnlyList<TimeEntry>> CreateReallocationAsync(
        DateOnly month,
        CreateWorkReallocation request,
        CancellationToken cancellationToken
    );

    /// <summary>Revises a draft or returned reallocation as one correction.</summary>
    Task<IReadOnlyList<TimeEntry>> ReviseReallocationAsync(
        DateOnly month,
        Guid reallocationId,
        ReviseWorkReallocation request,
        CancellationToken cancellationToken
    );

    /// <summary>Removes one of the caller's drafts before it is submitted for the first time.</summary>
    Task DiscardDraftAsync(
        DateOnly month,
        Guid entryId,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Atomically submits selected entries with eligible work dates and attribution.</summary>
    Task<IReadOnlyList<TimeEntry>> SubmitEntriesAsync(
        DateOnly month,
        TimeEntryBatch request,
        CancellationToken cancellationToken
    );

    /// <summary>Atomically confirms selected, unchanged provisional entries for work that has occurred.</summary>
    Task<IReadOnlyList<TimeEntry>> ConfirmProvisionalWorkAsync(
        DateOnly month,
        TimeEntryBatch request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists submitted and approved work for projects the caller is currently designated to review.</summary>
    Task<IReadOnlyList<TimeEntry>> ListProjectReviewsAsync(
        DateOnly month,
        CancellationToken cancellationToken
    );

    /// <summary>Approves the expected submitted version as the current primary or substitute project reviewer.</summary>
    Task<TimeEntry> ApproveEntryAsync(
        Guid entryId,
        ApproveTimeEntry request,
        CancellationToken cancellationToken
    );

    /// <summary>Atomically approves selected submitted revisions across the caller's designated projects.</summary>
    /// <remarks>Every entry must still be in scope and at its expected version.</remarks>
    Task<IReadOnlyList<TimeEntry>> ApproveEntriesAsync(
        TimeEntryBatch request,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the expected submitted or approved version, preserving the prior review and reason.</summary>
    Task<TimeEntry> ReturnEntryAsync(
        Guid entryId,
        ReturnTimeEntry request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads actual overtime and attributed requests for the caller's week.</summary>
    Task<OvertimeWeek> GetMyOvertimeWeekAsync(
        DateOnly anchorDate,
        CancellationToken cancellationToken
    );

    /// <summary>Requests authorization for actual hours on the caller's submitted entry.</summary>
    /// <remarks>Replaying the same request identity and contents returns the existing request.</remarks>
    Task<ReportedOvertimeRequest> RequestActualOvertimeAsync(
        Guid requestId,
        RequestActualOvertime request,
        CancellationToken cancellationToken
    );

    /// <summary>Requests approval for extra work on a dated project assignment before reporting that work.</summary>
    /// <remarks>Replaying the same request identity and contents returns the existing request. A
    /// person holding the host-configured number of undecided planned requests receives
    /// <c>time-reporting.overtime.too-many-pending</c> until one is decided.</remarks>
    Task<ReportedOvertimeRequest> RequestAdvanceOvertimeAsync(
        Guid requestId,
        RequestAdvanceOvertime request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists requests dated in the selected month for the caller's designated overtime projects.</summary>
    Task<IReadOnlyList<ReportedOvertimeRequest>> ListOvertimeApprovalsAsync(
        DateOnly month,
        CancellationToken cancellationToken
    );

    /// <summary>Decides a pending request at the expected version as its project's current overtime approver.</summary>
    Task<ReportedOvertimeRequest> DecideOvertimeAsync(
        Guid requestId,
        DecideOvertime request,
        CancellationToken cancellationToken
    );
}
