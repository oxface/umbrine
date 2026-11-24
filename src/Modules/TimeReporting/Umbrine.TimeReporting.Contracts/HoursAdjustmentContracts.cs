namespace Umbrine.TimeReporting.Contracts;

public sealed record TimeEntryAdjustment(
    Guid OriginalEntryId,
    DateOnly ReportingMonth,
    string Reason
);

public sealed record CreateHoursAdjustment(Guid OriginalEntryId, decimal Hours, string Reason);

public sealed record ReviseHoursAdjustment(decimal Hours, string Reason, long ExpectedVersion);
