using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.Contracts.Openings;

/// <summary>Opening text and inherited criterion expectations. Requirements always covers inherited criteria only.</summary>
public sealed record OpeningProposal(
    string Name,
    string Description,
    IReadOnlyList<OpeningRequirementDraft> Requirements,
    OpeningScopeProposal? Scope = null
)
{
    private readonly List<OpeningRequirementDraft> requirements = Requirements is null
        ? null!
        : Requirements.ToList();

    private OpeningProposal()
        : this("", "", [], null) { }

    public IReadOnlyList<OpeningRequirementDraft> Requirements
    {
        get => requirements?.AsReadOnly()!;
        init => requirements = value is null ? null! : value.ToList();
    }
}

/// <summary>Explicit proposed source selection; additional criteria carry their own expectations.
/// Null Scope preserves the saved selection and all additional expectations.</summary>
public sealed record OpeningScopeProposal(
    OpeningTypeSuggestion? OpeningType,
    IReadOnlyList<OpeningAdditionalCriterionProposal> AdditionalCriteria
)
{
    private readonly List<OpeningAdditionalCriterionProposal> additionalCriteria =
        AdditionalCriteria is null ? null! : AdditionalCriteria.ToList();

    private OpeningScopeProposal()
        : this(null, []) { }

    public IReadOnlyList<OpeningAdditionalCriterionProposal> AdditionalCriteria
    {
        get => additionalCriteria?.AsReadOnly()!;
        init => additionalCriteria = value is null ? null! : value.ToList();
    }
}

public sealed record OpeningTypeSuggestion(
    string Slug,
    int Revision,
    long ExpectedVersion,
    string Reason
);

/// <summary>Combines a reusable criterion decision with expectations specific to this Opening.</summary>
public sealed record OpeningAdditionalCriterionProposal(
    CriterionSuggestion Criterion,
    string? TargetLevelKey,
    OpeningPriority? Priority,
    string AssessmentNotes
)
{
    private OpeningAdditionalCriterionProposal()
        : this(null!, null, null, "") { }
}

/// <summary>Authorized type revision observed through the read-only catalogue tool.</summary>
public sealed record OpeningTypeCatalogueEntry(
    string Slug,
    long Version,
    OpeningTypeRevision Revision
)
{
    private OpeningTypeCatalogueEntry()
        : this("", 0, null!) { }
}

public sealed record OpeningDraftInput(
    OpeningDraft CurrentDraft,
    OpeningSource Source,
    string Feedback,
    OpeningProposal? PreviousProposal = null,
    IReadOnlyList<RatingScaleLevel>? RatingScale = null
);

public enum OpeningReviewDecision
{
    Accept = 1,
    Refine = 2,
    Discard = 3,
}

public sealed record OpeningReviewRequest(OpeningProposal Proposal);

public sealed record OpeningReviewResponse(
    OpeningReviewDecision Decision,
    OpeningDraftInput? Input = null
);

public sealed record OpeningAuthoringOutcome(bool Accepted);

public sealed record OpeningConversationMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    OpeningProposal? Proposal,
    OpeningSource? Source
);

public sealed record OpeningConversation(
    Guid Id,
    long Version,
    long InputVersion,
    string SourceVersion,
    string Status,
    IReadOnlyList<OpeningConversationMessage> Messages,
    OpeningProposal? Proposal,
    bool IsStale,
    OpeningSource? ProposalSource
);

public sealed record GenerateOpeningProposal(
    long ExpectedVersion,
    string ExpectedSourceVersion,
    string Instruction
);

public sealed record RefineOpeningProposal(
    long ExpectedVersion,
    string ExpectedSourceVersion,
    long ConversationVersion,
    string Instruction
);

public sealed record ApplyOpeningProposal(long ExpectedVersion, long ConversationVersion);

public sealed record CloseOpeningConversation(long ConversationVersion);

/// <summary>Owns private, durable Opening drafting for the current human and organization.</summary>
/// <remarks>Requires Opening maintenance and source viewing. Generation/refinement does not write business fields.
/// Apply checks record, conversation and source versions and commits content, audit and native state atomically.</remarks>
public interface IOpeningConversations
{
    Task<CriterionAssistanceStatus> GetAssistanceStatusAsync(CancellationToken cancellationToken);
    Task<OpeningConversation?> GetLatestConversationAsync(
        string slug,
        CancellationToken cancellationToken
    );
    Task<OpeningConversation> GenerateProposalAsync(
        string slug,
        GenerateOpeningProposal request,
        CancellationToken cancellationToken
    );
    Task<OpeningConversation> RefineProposalAsync(
        string slug,
        Guid conversationId,
        RefineOpeningProposal request,
        CancellationToken cancellationToken
    );
    Task<OpeningDetail> ApplyProposalAsync(
        string slug,
        Guid conversationId,
        ApplyOpeningProposal request,
        CancellationToken cancellationToken
    );
    Task<OpeningConversation> DiscardProposalAsync(
        string slug,
        Guid conversationId,
        CloseOpeningConversation request,
        CancellationToken cancellationToken
    );
}
