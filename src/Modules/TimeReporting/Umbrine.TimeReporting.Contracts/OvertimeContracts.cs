using System.Text.Json.Serialization;

namespace Umbrine.TimeReporting.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<OvertimeStatus>))]
public enum OvertimeStatus
{
    Pending = 1,
    Approved = 2,
    Refused = 3,
}

public sealed record ActualOvertimeCandidate(
    Guid EntryId,
    long EntryVersion,
    DateOnly WorkDate,
    string ProjectName,
    string ArticleName,
    decimal AvailableHours,
    IReadOnlyList<AvailableAdvanceOvertime> AdvanceApprovals
);

public sealed record AvailableAdvanceOvertime(
    Guid RequestId,
    decimal AvailableHours,
    DateTimeOffset RequestedAt,
    string? Description
);

public sealed record OvertimeWeek(
    DateOnly StartsOn,
    DateOnly EndsOn,
    decimal ExpectedHours,
    decimal AcceptedAbsenceHours,
    decimal ActualWorkedHours,
    decimal ExcessHours,
    decimal UnrequestedHours,
    IReadOnlyList<ActualOvertimeCandidate> Candidates,
    IReadOnlyList<ReportedOvertimeRequest> Requests
);

public sealed record ReportedOvertimeRequest(
    Guid Id,
    Guid? EntryId,
    string PersonName,
    string ProjectName,
    string? ArticleName,
    DateOnly WeekStart,
    DateOnly WorkDate,
    decimal? EntryHours,
    decimal Hours,
    string? Description,
    OvertimeStatus Status,
    DateTimeOffset RequestedAt,
    DateTimeOffset? DecidedAt,
    string? DecisionReason,
    long Version,
    DateOnly? AdjustmentMonth = null,
    Guid? AdvanceRequestId = null,
    bool AwaitsApproverReassignment = false,
    DateTimeOffset? VoidedAt = null
);

public sealed record RequestActualOvertime(
    Guid EntryId,
    long ExpectedEntryVersion,
    decimal Hours,
    string? Description = null,
    Guid? AdvanceRequestId = null
);

public sealed record RequestAdvanceOvertime(
    Guid ProjectId,
    DateOnly WorkDate,
    decimal Hours,
    string? Description = null
);

public sealed record DecideOvertime(
    OvertimeStatus Decision,
    long ExpectedVersion,
    string? Reason = null
);

public sealed class OvertimeConflictException : Exception;

public sealed class OvertimeNotFoundException : Exception;
