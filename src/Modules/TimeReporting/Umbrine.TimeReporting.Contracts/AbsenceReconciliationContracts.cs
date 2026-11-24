using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.TimeReporting.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<AbsenceReconciliationStatus>))]
public enum AbsenceReconciliationStatus
{
    Pending = 1,
    Applied = 2,
    Superseded = 3,
    Matched = 4,
}

public sealed record AbsenceReportingDelta(
    DateOnly WorkDate,
    decimal Hours,
    AbsenceReportingCategory Category,
    bool IsPaid,
    string? ProjectName,
    string? ArticleName
);

public sealed record AbsenceReconciliationProposal(
    Guid Id,
    Guid PersonId,
    string PersonName,
    Guid AbsenceId,
    long SourceVersion,
    AbsenceReportingCategory Category,
    DateOnly OriginalMonth,
    DateOnly ReportingMonth,
    IReadOnlyList<AbsenceReportingDelta> Changes,
    AbsenceReconciliationStatus Status,
    bool NeedsMapping,
    DateTimeOffset RecordedAt,
    DateTimeOffset? ApprovedAt,
    Guid? ApprovedByUserId,
    long Version
);

public sealed record ApproveAbsenceReconciliation(long ExpectedVersion);

/// <summary>Reviews reporting differences from Personnel changes to closed months.</summary>
public interface IAbsenceReconciliation
{
    /// <summary>Lists source proposals for a coordinator with reporting coverage access.</summary>
    Task<PagedResult<AbsenceReconciliationProposal>> ListAsync(
        AbsenceReconciliationStatus? status,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Applies one current source revision as an authorized reporting coordinator.</summary>
    Task<AbsenceReconciliationProposal> ApproveAsync(
        Guid proposalId,
        ApproveAbsenceReconciliation request,
        CancellationToken cancellationToken
    );
}
