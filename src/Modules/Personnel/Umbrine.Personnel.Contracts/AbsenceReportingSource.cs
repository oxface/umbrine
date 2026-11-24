namespace Umbrine.Personnel.Contracts;

public sealed record ReportableAbsence(
    Guid Id,
    Guid PersonId,
    AbsenceKind Kind,
    AbsenceStatus Status,
    AbsencePeriod Period,
    bool IsPaid,
    long Version
);

/// <summary>Provides reported sickness and historical accepted periods to the Time Reporting module.</summary>
/// <remarks>The consuming operation authorizes the specified person. It receives dates, quantities,
/// classification and source identity only. This contract has no direct HTTP endpoint.</remarks>
public interface IAbsenceReportingSource
{
    /// <summary>Lists reported sickness for the selected people in the admitted organization and inclusive date range.</summary>
    Task<IReadOnlyList<ReportableAbsence>> ListSicknessAsync(
        Guid[] personIds,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    );

    /// <summary>Gets the accepted periods at the supplied instant for selected absences in the admitted organization.</summary>
    /// <remarks>Pass absence IDs from an authorized reporting read. An ID is omitted if Personnel
    /// had no accepted state for it at the supplied instant.</remarks>
    Task<IReadOnlyDictionary<Guid, AbsencePeriod>> ListReportingPeriodsAtAsync(
        Guid[] absenceIds,
        DateTimeOffset at,
        CancellationToken cancellationToken
    );
}
