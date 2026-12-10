using System.Text.Json.Serialization;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ReviewAssistanceKind>))]
public enum ReviewAssistanceKind
{
    Preparation = 1,
    Contribution = 2,
    Consolidation = 3,
    SelfCoverage = 4,
    ConsolidationCoverage = 5,
}

public sealed record ReviewDraftProposal(
    ReviewPreparation? Preparation,
    ReviewContributionContent? Contribution,
    IReadOnlyList<string> VerificationQuestions,
    ReviewCoverageProposal? Coverage = null
);

public sealed record ReviewAssistantMessage(
    Guid Id,
    string Role,
    string Text,
    ReviewDraftProposal? Proposal,
    DateTimeOffset At
);

public sealed record ReviewAssistantConversation(
    Guid Id,
    long Version,
    ReviewAssistanceKind Kind,
    Guid? ParticipantId,
    string Status,
    bool IsStale,
    ReviewDraftProposal? Proposal,
    IReadOnlyList<ReviewAssistantMessage> Messages,
    ReviewCoverageContext? CoverageSource = null
);

public sealed record GenerateReviewDraft(
    ReviewAssistanceKind Kind,
    Guid? ParticipantId,
    string Instruction,
    long ExpectedReviewVersion
);

public sealed record RefineReviewDraft(string Instruction, long ExpectedVersion);

public sealed record AdoptReviewDraft(long ExpectedVersion, long ExpectedReviewVersion);

/// <summary>Provides author-private, resumable native MAF drafting and coverage checks for performance reviews.</summary>
/// <remarks>Every read/turn/adoption rechecks current review role and stage. Captures only server-filtered review inputs; never submits, advances stages or approves. Explicit adoption applies a draft or attaches an advisory coverage report using normal business validators and source versions, atomically with audit and the native decision. Inference is allowance-controlled; adoption/discard make no provider calls.</remarks>
public interface IPerformanceReviewAssistance
{
    /// <summary>Reports provider and persisted organization allowance configuration after review admission.</summary>
    Task<GrowthAssistanceStatus> StatusAsync(Guid reviewId, CancellationToken cancellationToken);

    /// <summary>Reads only the caller's latest conversation for the permitted editing responsibility.</summary>
    /// <remarks>
    /// Omits superseded initial failures. The remaining initial failure is a fallback only when no
    /// other eligible conversation exists. Explicitly discarded proposals remain eligible.
    /// </remarks>
    Task<ReviewAssistantConversation?> LatestAsync(
        Guid reviewId,
        ReviewAssistanceKind kind,
        Guid? participantId,
        CancellationToken cancellationToken
    );

    /// <summary>Starts a private reviewed-draft graph without holding a business source lock during inference.</summary>
    /// <remarks>
    /// A provider failure or allowance denial can record a failed turn and supersede earlier failed
    /// initial attempts for the same author and target before returning an error. These writes require
    /// live source access after the failure-retention lock is acquired.
    /// </remarks>
    Task<ReviewAssistantConversation> GenerateAsync(
        Guid reviewId,
        GenerateReviewDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Resumes the native checkpoint with newly captured stage-filtered sources.</summary>
    Task<ReviewAssistantConversation> RefineAsync(
        Guid reviewId,
        Guid conversationId,
        RefineReviewDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Applies the exact fresh draft proposal or explicitly attaches its coverage report, retaining independent human submission and decision actions.</summary>
    Task<PerformanceReviewDetail> AdoptAsync(
        Guid reviewId,
        Guid conversationId,
        AdoptReviewDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Ends an owned conversation without adopting its proposal or invoking inference.</summary>
    Task DiscardAsync(
        Guid reviewId,
        Guid conversationId,
        long expectedVersion,
        CancellationToken cancellationToken
    );
}

public sealed class PerformanceReviewAssistanceUnavailableException : Exception;
