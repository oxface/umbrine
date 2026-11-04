namespace Umbrine.Hiring.Contracts.Openings.Blueprints;

public sealed record OpeningBlueprintMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    OpeningBlueprintContent? Proposal
);

public sealed record OpeningBlueprintConversation(
    Guid Id,
    long Version,
    long InputVersion,
    string Status,
    IReadOnlyList<OpeningBlueprintMessage> Messages,
    OpeningBlueprintContent? Proposal,
    bool IsStale
);

public sealed record GenerateOpeningBlueprintProposal(long ExpectedVersion, string Instruction);

public sealed record RefineOpeningBlueprintProposal(
    long ExpectedVersion,
    long ConversationVersion,
    string Instruction
);

public sealed record ApplyOpeningBlueprintProposal(long ExpectedVersion, long ConversationVersion);

public sealed record CloseOpeningBlueprintConversation(long ConversationVersion);

public sealed record OpeningBlueprintAssistanceStatus(bool IsAvailable);

public sealed record OpeningBlueprintDraftInput(
    string Notes,
    OpeningDetail Opening,
    OpeningBlueprintContent CurrentDraft,
    string Feedback,
    OpeningBlueprintContent? PreviousProposal = null
);

public sealed record OpeningBlueprintReviewRequest(OpeningBlueprintContent Proposal);

/// <summary>Owns private, durable blueprint drafting and explicit adoption for the current human author.</summary>
/// <remarks>Opening maintenance and source viewing are required. Native state, visible history and adoption commit atomically;
/// no generation changes business content, publishes library content or selects candidate participants.</remarks>
public interface IOpeningBlueprintConversations
{
    Task<OpeningBlueprintAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    );
    Task<OpeningBlueprintConversation?> GetLatestConversationAsync(
        string openingSlug,
        CancellationToken cancellationToken
    );
    Task<OpeningBlueprintConversation> GenerateProposalAsync(
        string openingSlug,
        GenerateOpeningBlueprintProposal request,
        CancellationToken cancellationToken
    );
    Task<OpeningBlueprintConversation> RefineProposalAsync(
        string openingSlug,
        Guid conversationId,
        RefineOpeningBlueprintProposal request,
        CancellationToken cancellationToken
    );
    Task<OpeningBlueprintDetail> ApplyProposalAsync(
        string openingSlug,
        Guid conversationId,
        ApplyOpeningBlueprintProposal request,
        CancellationToken cancellationToken
    );
    Task<OpeningBlueprintConversation> DiscardProposalAsync(
        string openingSlug,
        Guid conversationId,
        CloseOpeningBlueprintConversation request,
        CancellationToken cancellationToken
    );
}
