namespace Umbrine.Personnel.Contracts;

/// <summary>Records reporting facts from an absence write in the active Personnel transaction.</summary>
/// <remarks>The composing host owns the transaction bridge. Private notes and decisions stay in Personnel.</remarks>
public interface IAbsenceReportingSink
{
    /// <summary>Records the saved source revision before the Personnel transaction commits.</summary>
    Task RecordAsync(ReportableAbsence change, CancellationToken cancellationToken);
}
