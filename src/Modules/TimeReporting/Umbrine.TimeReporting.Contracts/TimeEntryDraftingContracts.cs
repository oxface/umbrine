namespace Umbrine.TimeReporting.Contracts;

public sealed record DraftTimeEntries(string Instruction, long? ExpectedVersion, bool StartFresh);

public sealed record ApplyTimeEntryDraft(long ExpectedVersion, IReadOnlyList<int> SelectedRows);

public sealed record DiscardTimeEntryDraft(long ExpectedVersion);

public sealed record TimeEntryDraftSuggestion(
    DateOnly WorkDate,
    string Project,
    string Article,
    decimal Hours,
    bool IsProvisional
);

public sealed record TimeEntryDraftPreview(
    IReadOnlyList<TimeEntryDraftSuggestion> Entries,
    IReadOnlyList<string> Questions
);

public sealed record TimeEntryDraftTurn(
    string Instruction,
    DateTimeOffset At,
    TimeEntryDraftPreview? Proposal
);

public sealed record TimeEntryDraftConversation(
    long Version,
    bool IsStale,
    IReadOnlyList<TimeEntryDraftTurn> Turns,
    TimeEntryDraftPreview? Proposal
);

public sealed record TimeEntryDraftWorkspace(
    bool IsConfigured,
    TimeEntryDraftConversation? Conversation
);

/// <summary>Manages the caller's private time-entry proposals for one of their reporting months.</summary>
public interface ITimeEntryDrafting
{
    /// <summary>Restores the author's conversation and previews eligible rows without writing entries.</summary>
    Task<TimeEntryDraftWorkspace> GetAsync(DateOnly month, CancellationToken cancellationToken);

    /// <summary>Generates or refines a proposal for the author's current assignment context.</summary>
    Task<TimeEntryDraftWorkspace> SendAsync(
        DateOnly month,
        DraftTimeEntries request,
        CancellationToken cancellationToken
    );

    /// <summary>Saves selected suggestions as ordinary drafts in one transaction.</summary>
    Task<TimeEntryDraftWorkspace> ApplyAsync(
        DateOnly month,
        ApplyTimeEntryDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Closes the current proposal without changing reported work.</summary>
    Task<TimeEntryDraftWorkspace> DiscardAsync(
        DateOnly month,
        DiscardTimeEntryDraft request,
        CancellationToken cancellationToken
    );
}

public sealed class TimeEntryDraftConflictException : Exception;

public sealed class TimeEntryDraftUnavailableException : Exception;
