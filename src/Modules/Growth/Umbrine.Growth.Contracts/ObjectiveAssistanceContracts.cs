using System.Text.Json.Serialization;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ObjectiveAssistanceKind>))]
public enum ObjectiveAssistanceKind
{
    Objective = 1,
    Completion = 2,
    SubmittedClaim = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<ObjectiveAssistanceField>))]
public enum ObjectiveAssistanceField
{
    Title = 1,
    Activities = 2,
    EvidenceExpectations = 3,
    Requirements = 4,
    Deadline = 5,
    Narrative = 6,
}

[JsonConverter(typeof(JsonStringEnumConverter<CoverageOutcome>))]
public enum CoverageOutcome
{
    Supported = 1,
    Gap = 2,
    Contradiction = 3,
    NotEnoughInformation = 4,
    Partial = 5,
}

public sealed record ObjectivePlanProposal(
    string Title,
    string Activities,
    string EvidenceExpectations,
    DateOnly? DueOn,
    IReadOnlyList<ObjectiveRequirement> Requirements
);

public sealed record ObjectiveCoverageItem(
    string RequirementKey,
    CoverageOutcome Outcome,
    string Explanation,
    IReadOnlyList<string> EvidenceKeys,
    IReadOnlyList<string> VerificationQuestions
);

public sealed record ObjectiveAssistanceProposal(
    ObjectivePlanProposal? Objective,
    string Narrative,
    IReadOnlyList<ObjectiveCoverageItem> Coverage
);

public sealed record ObjectiveCoverageRequirement(
    string Key,
    string Description,
    ObjectiveRequirement? Reference
);

public sealed record ObjectiveAssistanceMessage(
    Guid Id,
    string Role,
    string Text,
    ObjectiveAssistanceProposal? Proposal,
    DateTimeOffset At
);

public sealed record ObjectiveAssistanceConversation(
    Guid Id,
    long Version,
    ObjectiveAssistanceKind Kind,
    string Status,
    bool IsOutdated,
    string SourceKey,
    ObjectiveAssistanceProposal? Proposal,
    IReadOnlyList<ObjectiveCoverageRequirement> Requirements,
    IReadOnlyList<ObjectiveAssistanceMessage> Messages
);

public sealed record ObjectiveAssistanceStatus(bool Available, bool CanGenerate);

public sealed record GenerateObjectiveAssistance(string Instruction, long ExpectedObjectiveVersion);

public sealed record RefineObjectiveAssistance(
    string Instruction,
    long ConversationVersion,
    long ExpectedObjectiveVersion
);

public sealed record ApplyObjectiveAssistance(
    long ConversationVersion,
    string SourceKey,
    IReadOnlyList<ObjectiveAssistanceField> Fields,
    bool AttachCoverage
);

public sealed record ObjectiveAssistanceApplication(
    ObjectiveAssistanceConversation Conversation,
    string? ReviewComment
);

public sealed record ObjectiveCoverageSource(
    Guid? AgreementId,
    Guid? SubmissionId,
    ObjectiveAgreementScope Scope,
    string Description,
    IReadOnlyList<RoadmapProgressEntry> Progress
);

public sealed record AppliedObjectiveAssistance(
    Guid Id,
    ObjectiveAssistanceKind Kind,
    string SourceKey,
    bool IsOutdated,
    DateTimeOffset AppliedAt,
    ObjectiveReviewActor AppliedBy,
    IReadOnlyList<ObjectiveCoverageRequirement> Requirements,
    ObjectiveAssistanceProposal Result,
    ObjectiveCoverageSource Source,
    string Model,
    string PromptVersion
);

/// <summary>Private objective drafting and completion assistance for the currently linked employee.</summary>
/// <remarks>Every operation rechecks ownership. Generation changes no business content; Apply validates exact sources and atomically adopts selected fields. Conversations remain private and human transitions are never inferred.</remarks>
public interface IMyObjectiveAssistance
{
    Task<ObjectiveAssistanceStatus> StatusAsync(
        string objectiveSlug,
        ObjectiveAssistanceKind kind,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceConversation?> LatestAsync(
        string objectiveSlug,
        ObjectiveAssistanceKind kind,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceConversation> GenerateAsync(
        string objectiveSlug,
        ObjectiveAssistanceKind kind,
        GenerateObjectiveAssistance request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceConversation> RefineAsync(
        string objectiveSlug,
        Guid conversationId,
        RefineObjectiveAssistance request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceApplication> ApplyAsync(
        string objectiveSlug,
        Guid conversationId,
        ApplyObjectiveAssistance request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceConversation> DiscardAsync(
        string objectiveSlug,
        Guid conversationId,
        long conversationVersion,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<AppliedObjectiveAssistance>> ResultsAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    );
}

/// <summary>Private, source-pinned coverage assistance for the currently designated independent objective approver.</summary>
/// <remarks>Assignment and approval capability grant objective-scoped context only. Applying a suggested comment populates the decision draft and makes no acceptance or return decision.</remarks>
public interface IAssignedObjectiveAssistance
{
    Task<ObjectiveAssistanceStatus> StatusAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceConversation?> LatestAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceConversation> GenerateAsync(
        string objectiveSlug,
        GenerateObjectiveAssistance request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceConversation> RefineAsync(
        string objectiveSlug,
        Guid conversationId,
        RefineObjectiveAssistance request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceApplication> ApplyAsync(
        string objectiveSlug,
        Guid conversationId,
        ApplyObjectiveAssistance request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveAssistanceConversation> DiscardAsync(
        string objectiveSlug,
        Guid conversationId,
        long conversationVersion,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<AppliedObjectiveAssistance>> ResultsAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    );
}

/// <summary>Reads explicitly attached advisory coverage through current whole-roadmap readership; never exposes conversations.</summary>
public interface ISharedObjectiveAssistance
{
    Task<IReadOnlyList<AppliedObjectiveAssistance>> ResultsAsync(
        string personSlug,
        string objectiveSlug,
        CancellationToken cancellationToken
    );
}

public sealed class ObjectiveAssistanceUnavailableException : Exception;
