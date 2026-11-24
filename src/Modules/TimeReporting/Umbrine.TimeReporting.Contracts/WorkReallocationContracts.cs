namespace Umbrine.TimeReporting.Contracts;

public sealed record TimeEntryReallocation(Guid Id, bool ProjectApproved);

public sealed record CreateWorkReallocation(
    Guid OriginalEntryId,
    Guid ProjectId,
    Guid ArticleId,
    decimal Hours,
    string Reason
);

public sealed record ReviseWorkReallocation(
    Guid ProjectId,
    Guid ArticleId,
    decimal Hours,
    string Reason,
    long ExpectedVersion
);
