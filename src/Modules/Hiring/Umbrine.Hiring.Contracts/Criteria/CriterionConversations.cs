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

public sealed record AdoptCriterionProposal(long ExpectedVersion, long ConversationVersion);

public sealed record CloseCriterionConversation(long ConversationVersion);

public sealed record CriterionAssistanceStatus(bool IsAvailable);

public interface ICriterionConversations
{
    Task<CriterionAssistanceStatus> StatusAsync(CancellationToken token);
    Task<CriterionConversation?> GetAsync(string criterionSlug, CancellationToken token);
    Task<CriterionConversation> GenerateAsync(
        string criterionSlug,
        GenerateCriterionProposal request,
        CancellationToken token
    );
    Task<CriterionConversation> RefineAsync(
        string criterionSlug,
        Guid conversationId,
        RefineCriterionProposal request,
        CancellationToken token
    );
    Task<CriterionDetail> AdoptAsync(
        string criterionSlug,
        Guid conversationId,
        AdoptCriterionProposal request,
        CancellationToken token
    );
    Task<CriterionConversation> DiscardAsync(
        string criterionSlug,
        Guid conversationId,
        CloseCriterionConversation request,
        CancellationToken token
    );
}
