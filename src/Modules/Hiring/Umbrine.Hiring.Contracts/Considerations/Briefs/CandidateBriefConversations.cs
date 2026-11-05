using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Contracts.Considerations.Briefs;

public sealed record CandidateBriefMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    CandidateBriefContent? Proposal
);

public sealed record CandidateBriefConversation(
    Guid Id,
    long Version,
    long InputVersion,
    string Status,
    IReadOnlyList<CandidateBriefMessage> Messages,
    CandidateBriefContent? Proposal,
    bool IsStale
);

public sealed record GenerateCandidateBriefProposal(long ExpectedVersion, string Instruction);

public sealed record RefineCandidateBriefProposal(
    long ExpectedVersion,
    long ConversationVersion,
    string Instruction
);

public sealed record ApplyCandidateBriefProposal(long ExpectedVersion, long ConversationVersion);

public sealed record CloseCandidateBriefConversation(long ConversationVersion);

public sealed record CandidateBriefAssistanceStatus(bool IsAvailable);

public sealed record CandidateBriefDraftInput(
    string CandidateName,
    CandidateContext Sources,
    OpeningDetail Opening,
    CandidateBriefContent CurrentDraft,
    string Feedback,
    CandidateBriefContent? PreviousProposal = null
);

public sealed record CandidateBriefReviewRequest(CandidateBriefContent Proposal);

/// <summary>Owns private, durable candidate brief drafting and explicit adoption for the current human author.</summary>
/// <remarks>Maintenance of an accessible consideration and viewing of its candidate/Opening sources are required. Native state, visible history and adoption commit atomically;
/// no generation changes business content, publishes library content or selects candidate participants.</remarks>
public interface ICandidateBriefConversations
{
    Task<CandidateBriefAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    );
    Task<CandidateBriefConversation?> GetLatestConversationAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    );
    Task<CandidateBriefConversation> GenerateProposalAsync(
        string considerationSlug,
        GenerateCandidateBriefProposal request,
        CancellationToken cancellationToken
    );
    Task<CandidateBriefConversation> RefineProposalAsync(
        string considerationSlug,
        Guid conversationId,
        RefineCandidateBriefProposal request,
        CancellationToken cancellationToken
    );
    Task<CandidateBriefDetail> ApplyProposalAsync(
        string considerationSlug,
        Guid conversationId,
        ApplyCandidateBriefProposal request,
        CancellationToken cancellationToken
    );
    Task<CandidateBriefConversation> DiscardProposalAsync(
        string considerationSlug,
        Guid conversationId,
        CloseCandidateBriefConversation request,
        CancellationToken cancellationToken
    );
}
