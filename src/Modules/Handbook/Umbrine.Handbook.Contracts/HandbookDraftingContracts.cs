namespace Umbrine.Handbook.Contracts;

public sealed record DraftHandbookMarkdown(
    string Instruction,
    string EditorMarkdown,
    long ExpectedPageVersion,
    long ExpectedConversationVersion
);

public sealed record HandbookDraftConversation(
    long Version,
    long PageVersion,
    string EditorMarkdown,
    string ProposedMarkdown,
    IReadOnlyList<string> Instructions
);

public sealed record HandbookDraftAssistantWorkspace(
    bool IsConfigured,
    HandbookDraftConversation? Conversation
);

/// <summary>Drafts Handbook Markdown in the current editor's private conversation.</summary>
public interface IHandbookDraftAssistant
{
    /// <summary>Loads the caller's saved proposal and instructions for a page they can edit.</summary>
    Task<HandbookDraftAssistantWorkspace> GetAsync(
        string slug,
        CancellationToken cancellationToken
    );

    /// <summary>Generates or refines a proposal against the observed page and editable Markdown.</summary>
    /// <remarks>Only the private conversation is changed by this operation.</remarks>
    Task<HandbookDraftAssistantWorkspace> SendAsync(
        string slug,
        DraftHandbookMarkdown request,
        CancellationToken cancellationToken
    );
}

public sealed class HandbookDraftUnavailableException()
    : Exception("Handbook drafting is unavailable.");
