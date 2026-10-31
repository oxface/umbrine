using System.Text.Json.Serialization;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Contracts.OpeningTypes;

[JsonConverter(typeof(JsonStringEnumConverter<CriterionSuggestionAction>))]
public enum CriterionSuggestionAction
{
    Reuse = 1,
    Create = 2,
    Revise = 3,
}

/// <summary>Describes the reconciliation requested independently of linking or creating a revision.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CriterionChangeIntent>))]
public enum CriterionChangeIntent
{
    Extend = 1,
    Reconcile = 2,
}

public sealed record CriterionSuggestion(
    string Key,
    CriterionSuggestionAction Action,
    string CriterionName,
    string Reason,
    string? CriterionSlug,
    int? Revision,
    long? ExpectedVersion,
    CriterionDraft? Content,
    CriterionChangeIntent? ChangeIntent = null
);

public sealed record OpeningTypeProposal(
    string Name,
    string Description,
    IReadOnlyList<CriterionSuggestion> Criteria
);

public sealed record OpeningTypeDraftInput(
    OpeningTypeDraft CurrentDraft,
    string Feedback,
    IReadOnlyList<RatingScaleLevel> RatingScale,
    OpeningTypeProposal? PreviousProposal = null
);

public sealed record CriterionCatalogueEntry(
    string Slug,
    long Version,
    bool HasDraft,
    CriterionRevision Revision,
    int? LatestPublishedRevision = null
);

public enum OpeningTypeReviewDecision
{
    Accept = 1,
    Refine = 2,
    Discard = 3,
}

public sealed record OpeningTypeReviewRequest(OpeningTypeProposal Proposal);

public sealed record OpeningTypeReviewResponse(
    OpeningTypeReviewDecision Decision,
    OpeningTypeDraftInput? Input = null
);

public sealed record OpeningTypeAuthoringOutcome(bool Accepted);

public sealed record OpeningTypeConversationMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    OpeningTypeProposal? Proposal
);

/// <summary>Server-observed source content and current shared-draft usage for a proposed change.</summary>
public sealed record OpeningTypeCriterionChange(
    string Key,
    CriterionDraft Before,
    int OtherOpeningTypeCount
);

public sealed record OpeningTypeConversation(
    Guid Id,
    long Version,
    long InputVersion,
    string Status,
    IReadOnlyList<OpeningTypeConversationMessage> Messages,
    OpeningTypeProposal? Proposal,
    bool IsStale,
    IReadOnlyList<OpeningTypeCriterionChange> Changes
);

public sealed record GenerateOpeningTypeProposal(long ExpectedVersion, string Instruction);

public sealed record RefineOpeningTypeProposal(
    long ExpectedVersion,
    long ConversationVersion,
    string Instruction
);

public sealed record ApplyOpeningTypeProposal(long ExpectedVersion, long ConversationVersion);

public sealed record CloseOpeningTypeConversation(long ConversationVersion);

/// <summary>Owns private, human-reviewed drafting conversations for the current organization and author.</summary>
/// <remarks>Business writes occur only on explicit Apply. Mutations check permission, record/conversation versions and serialized conversation ownership; failed inference preserves the previously committed native head.</remarks>
public interface IOpeningTypeConversations
{
    /// <summary>Checks whether the caller can use configured and funded assistance.</summary>
    Task<CriterionAssistanceStatus> GetAssistanceStatusAsync(CancellationToken cancellationToken);

    /// <summary>Returns this author's latest conversation, including its complete visible transcript, or null.</summary>
    Task<OpeningTypeConversation?> GetLatestConversationAsync(
        string slug,
        CancellationToken cancellationToken
    );

    /// <summary>Starts a private proposal without creating or changing criterion business records.</summary>
    Task<OpeningTypeConversation> GenerateProposalAsync(
        string slug,
        GenerateOpeningTypeProposal request,
        CancellationToken cancellationToken
    );

    /// <summary>Resumes the selected checkpoint using the latest saved draft and human feedback.</summary>
    Task<OpeningTypeConversation> RefineProposalAsync(
        string slug,
        Guid conversationId,
        RefineOpeningTypeProposal request,
        CancellationToken cancellationToken
    );

    /// <summary>Atomically applies the reviewed proposal and audit/provenance with its native workflow decision.</summary>
    Task<OpeningTypeDetail> ApplyProposalAsync(
        string slug,
        Guid conversationId,
        ApplyOpeningTypeProposal request,
        CancellationToken cancellationToken
    );

    /// <summary>Closes the pending proposal without reverting already applied business changes.</summary>
    Task<OpeningTypeConversation> DiscardProposalAsync(
        string slug,
        Guid conversationId,
        CloseOpeningTypeConversation request,
        CancellationToken cancellationToken
    );
}
