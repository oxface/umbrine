namespace Umbrine.TimeReporting.Drafting;

internal sealed record ProposedTimeEntry(
    DateOnly WorkDate,
    Guid ProjectId,
    Guid ArticleId,
    decimal Hours
);

internal sealed record TimeEntryDraftProposal(
    IReadOnlyList<ProposedTimeEntry> Entries,
    IReadOnlyList<string> Questions
);
