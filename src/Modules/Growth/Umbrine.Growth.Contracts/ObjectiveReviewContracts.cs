using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ObjectiveReviewStatus>))]
public enum ObjectiveReviewStatus
{
    Draft = 1,
    AgreementPending = 2,
    AgreementReturned = 3,
    Agreed = 4,
    ClaimPending = 5,
    ClaimReturned = 6,
    Accepted = 7,
    Cancelled = 8,
    CancellationPending = 9,
}

[JsonConverter(typeof(JsonStringEnumConverter<ObjectiveFindingOutcome>))]
public enum ObjectiveFindingOutcome
{
    Demonstrated = 1,
    Gap = 2,
    NotAssessed = 3,
}

public sealed record ObjectiveReviewActor(Guid UserId, Guid PersonId, string DisplayName);

public sealed record ObjectiveAgreementScope(
    string Title,
    string Activities,
    string EvidenceExpectations,
    DateOnly? DueOn,
    IReadOnlyList<ObjectiveRequirement> Requirements
);

public sealed record ObjectiveAgreementRequest(
    Guid Id,
    ObjectiveAgreementScope Scope,
    ObjectiveReviewActor RequestedBy,
    DateTimeOffset RequestedAt
);

public sealed record ObjectiveAgreementDecision(
    Guid Id,
    Guid RequestId,
    bool IsAgreed,
    string Explanation,
    ObjectiveReviewActor DecidedBy,
    DateTimeOffset DecidedAt
);

public sealed record ObjectiveClaimDraft(
    long Version,
    string Description,
    IReadOnlyList<string> ProgressKeys
);

public sealed record ObjectiveClaimSubmission(
    Guid Id,
    Guid AgreementId,
    string Description,
    IReadOnlyList<RoadmapProgressEntry> Progress,
    ObjectiveReviewActor SubmittedBy,
    DateTimeOffset SubmittedAt
);

public sealed record ObjectiveFindingDraft(
    ObjectiveRequirement? Requirement,
    string CustomRequirement,
    ObjectiveFindingOutcome Outcome,
    string Explanation,
    IReadOnlyList<string> EvidenceKeys
);

public sealed record ObjectiveFinding(Guid Id, ObjectiveFindingDraft Content);

public sealed record ObjectiveClaimDecision(
    Guid Id,
    Guid SubmissionId,
    bool IsAccepted,
    string Explanation,
    IReadOnlyList<ObjectiveFinding> Findings,
    IReadOnlyList<Guid> RetainedFindingIds,
    ObjectiveReviewActor DecidedBy,
    DateTimeOffset DecidedAt
);

public sealed record ObjectiveReviewDetail(
    string ObjectiveSlug,
    long Version,
    long AssignmentVersion,
    IReadOnlyList<RoadmapAssessor> Assessors,
    ObjectiveReviewStatus Status,
    Guid? CurrentAgreementId,
    Guid? CurrentSubmissionId,
    ObjectiveClaimDraft ClaimDraft,
    IReadOnlyList<ObjectiveAgreementRequest> AgreementRequests,
    IReadOnlyList<ObjectiveAgreementDecision> AgreementDecisions,
    IReadOnlyList<ObjectiveClaimSubmission> Submissions,
    IReadOnlyList<ObjectiveClaimDecision> Decisions,
    bool IsRoadmapClosed,
    bool CanDecide,
    bool CanRequestCancellation,
    IReadOnlyList<ObjectiveCancellationRequest> CancellationRequests,
    IReadOnlyList<ObjectiveCancellationDecision> CancellationDecisions
);

public sealed record ObjectiveReviewWorkspace(
    string PersonSlug,
    string DisplayName,
    RoadmapObjectiveDetail Objective,
    ObjectiveReviewDetail Review
);

public sealed record ObjectiveReviewSummary(
    string PersonSlug,
    string DisplayName,
    string ObjectiveSlug,
    string Title,
    ObjectiveReviewStatus Status,
    bool NeedsMyAction,
    bool IsOwn,
    Guid RoadmapId
);

public sealed record RequestObjectiveAgreement(long ExpectedVersion, long ExpectedObjectiveVersion);

public sealed record DecideObjectiveAgreement(
    Guid RequestId,
    bool IsAgreed,
    string Explanation,
    long ExpectedVersion,
    long ExpectedAssignmentVersion
);

public sealed record SaveObjectiveClaimDraft(
    string Description,
    IReadOnlyList<string> ProgressKeys,
    long ExpectedVersion
);

public sealed record SubmitObjectiveClaim(
    long ExpectedVersion,
    long ExpectedDraftVersion,
    long ExpectedObjectiveVersion
);

public sealed record DecideObjectiveClaim(
    Guid SubmissionId,
    bool IsAccepted,
    string Explanation,
    IReadOnlyList<ObjectiveFindingDraft> Findings,
    IReadOnlyList<Guid> RetainedFindingIds,
    long ExpectedVersion,
    long ExpectedAssignmentVersion
);

/// <summary>Own-person agreement and completion submissions; never confirms a skill level.</summary>
/// <remarks>Derives the employee from the current linked account. Explicit submissions retain immutable
/// sources; saving drafts does not submit them. All operations reevaluate live admission.</remarks>
public interface IMyObjectiveReviews
{
    Task<ObjectiveReviewDetail> GetAsync(string objectiveSlug, CancellationToken cancellationToken);
    Task<ObjectiveReviewDetail> RequestAgreementAsync(
        string objectiveSlug,
        RequestObjectiveAgreement request,
        CancellationToken cancellationToken
    );

    /// <summary>Requests cancellation of previously agreed work and pauses its current review.</summary>
    Task<ObjectiveReviewDetail> RequestCancellationAsync(
        string objectiveSlug,
        RequestObjectiveCancellation request,
        CancellationToken cancellationToken
    );

    /// <summary>Withdraws the employee's pending cancellation and resumes the prior review.</summary>
    Task<ObjectiveReviewDetail> WithdrawCancellationAsync(
        string objectiveSlug,
        WithdrawObjectiveCancellation request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveReviewDetail> SaveClaimDraftAsync(
        string objectiveSlug,
        SaveObjectiveClaimDraft request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveReviewDetail> SubmitClaimAsync(
        string objectiveSlug,
        SubmitObjectiveClaim request,
        CancellationToken cancellationToken
    );
}

/// <summary>Reviews objectives through an explicit roadmap assessor assignment and approval capability.</summary>
/// <remarks>Roadmap assignment and current account/person identities restrict every read and decision.
/// Definitions are limited to this objective's current or retained requirements; private assistant dialogue is not included. Decisions target exact current submitted sources.</remarks>
public interface IAssignedObjectiveReviews
{
    Task<PagedResult<ObjectiveReviewSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );
    Task<ObjectiveReviewWorkspace> GetAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    );
    Task<ObjectiveReviewDetail> DecideAgreementAsync(
        string objectiveSlug,
        DecideObjectiveAgreement request,
        CancellationToken cancellationToken
    );
    Task<ObjectiveReviewDetail> DecideClaimAsync(
        string objectiveSlug,
        DecideObjectiveClaim request,
        CancellationToken cancellationToken
    );

    /// <summary>Records an assigned assessor's decision on the exact pending cancellation.</summary>
    Task<ObjectiveReviewDetail> DecideCancellationAsync(
        string objectiveSlug,
        DecideObjectiveCancellation request,
        CancellationToken cancellationToken
    );
    Task<SkillRevision> SkillAsync(
        string objectiveSlug,
        string skillSlug,
        int revision,
        CancellationToken cancellationToken
    );

    /// <summary>Pages change summaries of the assigned objective; snapshots are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string objectiveSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained snapshot after the same current-reviewer admission as <see cref="HistoryAsync"/>; an entry of another objective is not found.</summary>
    Task<GrowthHistoryEntry> HistoryEntryAsync(
        string objectiveSlug,
        Guid entryId,
        CancellationToken cancellationToken
    );
}

/// <summary>Reads applied review records through roadmap admission; decisions remain separate authorized operations.</summary>
public interface ISharedObjectiveReviews
{
    Task<ObjectiveReviewDetail> GetAsync(
        string personSlug,
        string objectiveSlug,
        CancellationToken cancellationToken
    );
}

/// <summary>Projects current Growth review responsibilities for the admitted linked person.</summary>
/// <remarks>Includes assigned reviews and the employee's returned work using their respective
/// capabilities. Source reads/actions still enforce current admission; this is not an inbox grant.</remarks>
public interface IMyObjectiveReviewWork
{
    Task<PagedResult<ObjectiveReviewSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );
}
