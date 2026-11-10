using Umbrine.Hiring.Contracts.InterviewMethods;

namespace Umbrine.Hiring.Contracts.InterviewContent;

public sealed record InterviewContentMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    InterviewContentProposal? Proposal
);

public sealed record InterviewContentConversation(
    Guid Id,
    long Version,
    long InputVersion,
    string Status,
    IReadOnlyList<InterviewContentMessage> Messages,
    InterviewContentProposal? Proposal,
    bool IsStale
);

public sealed record GenerateInterviewContentProposal(long ExpectedVersion, string Instruction);

public sealed record RefineInterviewContentProposal(
    long ExpectedVersion,
    long ConversationVersion,
    string Instruction
);

public sealed record ApplyInterviewContentProposal(long ExpectedVersion, long ConversationVersion);

public sealed record CloseInterviewContentConversation(
    long ConversationVersion,
    string Reason = ""
);

public sealed record InterviewContentAssistanceStatus(bool IsAvailable);

/// <summary>Owns private, durable interview-content proposals for the current author and organization.</summary>
/// <remarks>Explicit Apply alone changes business content. Mutations serialize conversation writes and check author, record/source versions, permissions and allowance.
/// Checkpoints, working history, visible transcript and business changes commit in the caller-owned application transaction; failed inference retains its previous durable head.</remarks>
public interface IInterviewContentConversations
{
    Task<InterviewContentAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    );
    Task<InterviewContentConversation?> GetLatestConversationAsync(
        string itemSlug,
        CancellationToken cancellationToken
    );
    Task<InterviewContentConversation> GenerateProposalAsync(
        string itemSlug,
        GenerateInterviewContentProposal request,
        CancellationToken cancellationToken
    );
    Task<InterviewContentConversation> RefineProposalAsync(
        string itemSlug,
        Guid conversationId,
        RefineInterviewContentProposal request,
        CancellationToken cancellationToken
    );
    Task<InterviewContentDetail> ApplyProposalAsync(
        string itemSlug,
        Guid conversationId,
        ApplyInterviewContentProposal request,
        CancellationToken cancellationToken
    );
    Task<InterviewContentConversation> DiscardProposalAsync(
        string itemSlug,
        Guid conversationId,
        CloseInterviewContentConversation request,
        CancellationToken cancellationToken
    );
}

public sealed record InterviewContentDraftInput(
    string Notes,
    InterviewContentKind Kind,
    InterviewContentProposal CurrentDraft,
    IReadOnlyList<InterviewCriterionSource> Criteria,
    string Feedback,
    InterviewContentAvoidanceContext? Library = null
)
{
    public InterviewMethodContext Method { get; init; } = new("", "");
}

public sealed record InterviewContentReviewRequest(InterviewContentProposal Proposal);
