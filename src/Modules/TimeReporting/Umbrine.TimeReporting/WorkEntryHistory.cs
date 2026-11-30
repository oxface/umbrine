using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed record WorkEntryHistory(
    WorkEntryAction Action,
    WorkEntryDetails Details,
    ReportingActor Actor,
    string? ReturnReason = null,
    string? Clarification = null,
    string? WorkNote = null
);
