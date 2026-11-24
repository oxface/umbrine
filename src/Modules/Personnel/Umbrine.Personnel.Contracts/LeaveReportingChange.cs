namespace Umbrine.Personnel.Contracts;

public sealed record LeaveReportingChange(
    Guid Id,
    Guid PersonId,
    AbsenceStatus Status,
    DateOnly StartsOn,
    DateOnly EndsOn,
    decimal? RecordedHours,
    bool IsPaid,
    long Version
);

/// <summary>Records a submitted leave request or subsequent decision for Time Reporting.</summary>
/// <remarks>The host composes this sink. It runs after Personnel writes and before its transaction
/// commits. Only source facts cross this boundary. Private text stays in Personnel.</remarks>
public interface ILeaveReportingSink
{
    /// <summary>Persists the reporting facts in the active Personnel transaction.</summary>
    Task RecordAsync(LeaveReportingChange change, CancellationToken cancellationToken);
}
