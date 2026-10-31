namespace Umbrine.Hiring.Contracts.Criteria;

public enum CriterionProposalScope
{
    WholeCriterion = 1,
    Description = 2,
    Rubric = 3,
}

public sealed record ConversationMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    CriterionDraft? Proposal
);

public sealed record CriterionConversation(
    Guid Id,
    long Version,
    long InputVersion,
    string Status,
    IReadOnlyList<ConversationMessage> Messages,
    CriterionDraft? Proposal,
    CriterionProposalScope Scope,
    bool IsStale
);

public sealed record GenerateCriterionProposal(
    long ExpectedVersion,
    string Instruction,
    CriterionProposalScope Scope
);

public sealed record RefineCriterionProposal(
    long ExpectedVersion,
    long ConversationVersion,
    string Instruction,
    CriterionProposalScope Scope
);

public sealed record ApplyCriterionProposal(long ExpectedVersion, long ConversationVersion);

public sealed record CloseCriterionConversation(long ConversationVersion);

public sealed record CriterionAssistanceStatus(bool IsAvailable);

/// <summary>Owns private, human-reviewed drafting conversations for the current organization and author.</summary>
/// <remarks>Business writes occur only on explicit Apply. Mutations check permission, record/conversation versions and serialized conversation ownership; failed inference preserves the previously committed native head.</remarks>
public interface ICriterionConversations
{
    /// <summary>Checks whether the caller can use configured and funded assistance.</summary>
    Task<CriterionAssistanceStatus> GetAssistanceStatusAsync(CancellationToken cancellationToken);

    /// <summary>Returns this author's latest conversation, including its complete visible transcript, or null.</summary>
    Task<CriterionConversation?> GetLatestConversationAsync(
        string criterionSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Starts a private proposal without creating or changing criterion business records.</summary>
    Task<CriterionConversation> GenerateProposalAsync(
        string criterionSlug,
        GenerateCriterionProposal request,
        CancellationToken cancellationToken
    );

    /// <summary>Resumes the selected checkpoint using the latest saved draft and human feedback.</summary>
    Task<CriterionConversation> RefineProposalAsync(
        string criterionSlug,
        Guid conversationId,
        RefineCriterionProposal request,
        CancellationToken cancellationToken
    );

    /// <summary>Atomically applies the reviewed proposal and audit/provenance with its native workflow decision.</summary>
    Task<CriterionDetail> ApplyProposalAsync(
        string criterionSlug,
        Guid conversationId,
        ApplyCriterionProposal request,
        CancellationToken cancellationToken
    );

    /// <summary>Closes the pending proposal without reverting already applied business changes.</summary>
    Task<CriterionConversation> DiscardProposalAsync(
        string criterionSlug,
        Guid conversationId,
        CloseCriterionConversation request,
        CancellationToken cancellationToken
    );
}
