namespace Umbrine.TimeReporting.Contracts;

public sealed record ReportingMonthReadiness(
    decimal ExpectedHours,
    decimal ApprovedWorkHours,
    decimal AcceptedAbsenceHours,
    decimal PendingLeaveHours,
    bool HasUnmappedAbsence,
    bool HasIncompleteReviews,
    bool HasPendingOvertime
);

public sealed record ReportingMonthClosing(
    DateTimeOffset ClosedAt,
    Guid ClosedByUserId,
    decimal ProvisionalLeaveHours
);

public sealed record CloseReportingMonth(bool CountPendingLeave);

/// <summary>Finalizes one person's reporting month in the current organization.</summary>
public interface IReportingMonthClosure
{
    /// <summary>Closes a ready month as an authorized reporting coordinator.</summary>
    Task<ReportingMonthClosing> CloseAsync(
        Guid personId,
        DateOnly month,
        CloseReportingMonth request,
        CancellationToken cancellationToken
    );
}

public sealed class ReportingMonthClosedException : Exception;

public sealed class ReportingMonthNotReadyException : Exception;

public sealed class ReportingPersonNotFoundException : Exception;
