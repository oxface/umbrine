namespace Umbrine.TimeReporting;

internal sealed record OvertimeWork(
    Guid ProjectId,
    string ProjectName,
    string? ArticleName,
    DateOnly WorkDate,
    decimal? EntryHours
);
