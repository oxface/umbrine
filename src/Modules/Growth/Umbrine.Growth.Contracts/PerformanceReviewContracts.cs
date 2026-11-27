using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public static class PerformanceReviewPermissions
{
    public const string Prepare = "growth.review.prepare";
    public const string ConfigureRecurrence = "growth.review.recurrence.configure";
    public const string Contribute = "growth.review.contribute";
    public const string Consolidate = "growth.review.consolidate";
    public const string Approve = "growth.review.approve";
    public const string ReturnStage = "growth.review.return-stage";
    public const string IncludeSources = "growth.review.include-sources";
    public const string Cancel = "growth.review.cancel";
}

[JsonConverter(typeof(JsonStringEnumConverter<PerformanceReviewState>))]
public enum PerformanceReviewState
{
    Draft = 1,
    Assessing = 2,
    Consolidating = 3,
    AwaitingApproval = 4,
    Closed = 5,
    Cancelled = 6,
}

[JsonConverter(typeof(JsonStringEnumConverter<ReviewFindingOutcome>))]
public enum ReviewFindingOutcome
{
    NotAssessed = 1,
    Demonstrated = 2,
    NotDemonstrated = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<ReviewLevelDecision>))]
public enum ReviewLevelDecision
{
    Retain = 1,
    Confirm = 2,
    Withdraw = 3,
}

public sealed record ReviewPerson(Guid UserId, string Name);

public sealed record ReviewSubject(Guid PersonId, string PersonSlug, string Name);

public sealed record ReviewParticipantSetup(Guid UserId, bool Required);

public sealed record ReviewStageSetup(
    string Key,
    string Name,
    IReadOnlyList<ReviewParticipantSetup> Participants
);

public sealed record ReviewSkillSelection(
    string SkillSlug,
    int Revision,
    string TargetLevelKey,
    IReadOnlyList<string> PointKeys
);

public sealed record ReviewPreparation(
    string Title,
    string Reason,
    bool IsPartial,
    DateOnly? DueOn,
    JobProfileReference? CurrentProfile,
    JobProfileReference? TargetProfile,
    Guid? ConsolidatorUserId,
    Guid? ApproverUserId,
    IReadOnlyList<Guid> CoordinatorUserIds,
    IReadOnlyList<ReviewStageSetup> Stages,
    IReadOnlyList<ReviewSkillSelection> Skills
);

public sealed record ReviewParticipantSuggestion(
    ReviewPerson Person,
    bool IsMentor,
    bool IsRoadmapAssessor,
    bool CanContribute,
    bool CanConsolidate,
    bool CanApprove,
    bool IsDirectManager = false
);

public sealed record ReviewDirectManager(string Name, DateOnly AsOf);

public sealed record ReviewSetupSuggestions(
    IReadOnlyList<JobProfileReference> CurrentProfiles,
    IReadOnlyList<ReviewParticipantSuggestion> People,
    ReviewDirectManager? DirectManager
);

public sealed record ReviewMeetingAttendees(
    long Version,
    IReadOnlyList<ReviewPerson> Attendees,
    IReadOnlyList<ReviewPerson> Candidates
);

public sealed record ChangeReviewMeetingAttendees(
    IReadOnlyList<Guid> UserIds,
    long ExpectedVersion
);

public sealed record SaveReviewPreparation(ReviewPreparation Content, long ExpectedVersion);

public sealed record CreatePerformanceReview(string PersonSlug);

public sealed record PerformanceReviewSummary(
    Guid Id,
    string Title,
    ReviewSubject Person,
    PerformanceReviewState State,
    string? ActiveStage,
    int PendingParticipants,
    DateTimeOffset? ClosedAt
);

public sealed record ReviewSkillScope(
    string SkillSlug,
    int Revision,
    string Name,
    string TargetLevelKey,
    IReadOnlyList<string> PointKeys,
    SkillDraft Rubric,
    IReadOnlyList<SkillTag> Tags
);

public sealed record ReviewStageProgress(
    string Key,
    string Name,
    int Position,
    bool IsClosed,
    int Pending
);

public sealed record ReviewParticipant(
    Guid Id,
    string StageKey,
    ReviewPerson Person,
    bool Required,
    bool IsActive,
    long Version,
    bool Submitted,
    bool NeedsRevision,
    bool AfterDisclosure,
    IReadOnlyList<string> RequestedSkills,
    bool IsSelfAssessment = false,
    bool CanEdit = false
);

[JsonConverter(typeof(JsonStringEnumConverter<ReviewFindingBasis>))]
public enum ReviewFindingBasis
{
    NewAssessment = 1,
    CarriedForward = 2,
    Reaffirmed = 3,
}

public sealed record ReviewSkillFinding(
    string SkillSlug,
    ReviewFindingOutcome Outcome,
    string? LevelKey,
    string Narrative,
    IReadOnlyList<string> AssessedPointKeys,
    string DeferralReason,
    ReviewLevelDecision LevelDecision,
    ReviewFindingBasis Basis = ReviewFindingBasis.NewAssessment,
    Guid? PriorSourceId = null,
    ReviewExperienceConfirmation? ExperienceConfirmation = null
);

public sealed record ReviewContributionContent(
    IReadOnlyList<ReviewSkillFinding> Skills,
    string OverallConclusion
);

public sealed record ReviewContribution(
    Guid ParticipantId,
    long Version,
    ReviewContributionContent Content,
    DateTimeOffset? SubmittedAt,
    bool AfterDisclosure,
    IReadOnlyList<ReviewSkillScope> Scope
);

public sealed record SaveReviewContribution(
    long ExpectedVersion,
    ReviewContributionContent Content
);

public sealed record SubmitReviewContribution(long ExpectedReviewVersion, long ExpectedVersion);

public sealed record ReviewConsolidation(
    long Version,
    ReviewContributionContent Content,
    string InputStamp,
    bool IsStale
);

public sealed record SaveReviewConsolidation(
    long ExpectedReviewVersion,
    long ExpectedVersion,
    ReviewContributionContent Content
);

public sealed record SubmitReviewConsolidation(long ExpectedReviewVersion, long ExpectedVersion);

public sealed record DecidePerformanceReview(
    long ExpectedVersion,
    long ConsolidationVersion,
    bool Approve,
    string Reason
);

public sealed record ReturnReviewWork(
    long ExpectedVersion,
    IReadOnlyList<Guid> ParticipantIds,
    IReadOnlyList<string> SkillSlugs,
    string Reason
);

public sealed record CancelPerformanceReview(long ExpectedVersion, string Reason);

public sealed record ChangeReviewResponsibilities(
    long ExpectedVersion,
    Guid ConsolidatorUserId,
    Guid ApproverUserId,
    IReadOnlyList<Guid> CoordinatorUserIds,
    string Reason
);

public sealed record AddReviewAssessor(
    long ExpectedVersion,
    string StageKey,
    Guid UserId,
    bool Required,
    string Reason
);

public sealed record RemoveReviewParticipant(
    long ExpectedVersion,
    Guid ParticipantId,
    string Reason
);

public sealed record ChangeReviewScope(
    long ExpectedVersion,
    IReadOnlyList<ReviewSkillSelection> Skills,
    string Reason
);

public sealed record ReplaceReviewParticipant(
    long ExpectedVersion,
    Guid ParticipantId,
    Guid UserId,
    string Reason
);

public sealed record ReviewSource(
    Guid Id,
    string Kind,
    string SkillSlug,
    int Revision,
    string? PointKey,
    ObjectiveFindingOutcome? Outcome,
    string Title,
    string Description,
    string Author,
    DateTimeOffset AssessedAt,
    string? LevelKey,
    IReadOnlyList<RoadmapProgressEntry> Evidence,
    string OriginKey,
    string ScopeKey,
    ReviewExperienceSource? Experience = null
);

public sealed record ReviewProcessEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    ReviewPerson Actor,
    string Action,
    string Reason,
    IReadOnlyList<Guid>? ParticipantIds = null,
    IReadOnlyList<string>? SkillSlugs = null
);

public sealed record PerformanceReviewDetail(
    Guid Id,
    long Version,
    ReviewSubject Person,
    PerformanceReviewState State,
    ReviewPreparation Preparation,
    IReadOnlyList<ReviewSkillScope> Skills,
    IReadOnlyList<ReviewStageProgress> Stages,
    IReadOnlyList<ReviewParticipant> Participants,
    IReadOnlyList<ReviewContribution> Contributions,
    ReviewConsolidation? Consolidation,
    IReadOnlyList<ReviewSource> Sources,
    IReadOnlyList<ReviewProcessEntry> History,
    IReadOnlyList<ReviewPerson> AssignedPeople,
    bool CanPrepare,
    bool CanContribute,
    bool CanConsolidate,
    bool CanApprove,
    bool CanReturn,
    bool CanCancel,
    bool CanCoordinate,
    bool CanIncludeSources,
    DateTimeOffset? ClosedAt,
    ExperiencePolicy? ExperiencePolicy = null,
    IReadOnlyList<ReviewExperienceCalculation>? ExperienceResults = null,
    IReadOnlyList<AppliedReviewCoverage>? CoverageReports = null,
    bool CanViewMeetingAttendees = false
);

/// <summary>Owns native full/partial performance reviews, independent contribution collection and final approval.</summary>
/// <remarks>All operations require live organization admission and explicit review responsibility. Assigned HR and preparation permission are required for setup/initiation; each later action also requires its role-specific permission. Each write commits its business changes and audit atomically, checks observed versions, and serializes transitions. Read models exclude peer drafts and unreleased employee feedback. Approval closes the exact consolidation and publishes only explicit level decisions.</remarks>
public interface IPerformanceReviews
{
    /// <summary>Reads policy-calculated XP proposals from included snapshots after normal review admission; this does not share new material or confirm XP.</summary>
    Task<ReviewRecordedWork> RecordedWorkAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Explicitly applies selected source-pinned XP proposals to an editable consolidation using its normal save validation and audit transaction.</summary>
    Task<PerformanceReviewDetail> ApplyExperienceProposalsAsync(
        Guid id,
        ApplyReviewExperienceProposals request,
        CancellationToken cancellationToken
    );

    /// <summary>Explicitly includes permitted roadmap work and fills missing self-assessment narratives without assigning proficiency.</summary>
    Task<PerformanceReviewDetail> PrepareSelfAssessmentAsync(
        Guid id,
        Guid participantId,
        SubmitReviewContribution request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists metadata for currently admitted reviews, without private feedback.</summary>
    Task<PagedResult<PerformanceReviewSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Lists applied people for whom the caller is an assigned HR preparer.</summary>
    Task<IReadOnlyList<ReviewSubject>> SubjectsAsync(CancellationToken cancellationToken);

    /// <summary>Lists active organization accounts for explicit review responsibilities; assignment grants no permission.</summary>
    Task<IReadOnlyList<ReviewPerson>> CandidatesAsync(CancellationToken cancellationToken);

    /// <summary>Lists published job profiles for review setup.</summary>
    Task<PagedResult<JobProfileReference>> ProfilesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Reads exact published requirements for explicit bulk scope selection.</summary>
    Task<PublishedJobProfile> ProfileAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    );

    /// <summary>Suggests existing profile and participant assignments without granting review authority.</summary>
    Task<ReviewSetupSuggestions> SuggestionsAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Finds eligible assessors whose declarations match the saved scope for assigned HR.</summary>
    Task<ReviewAssessorCoverage> AssessorCoverageAsync(
        Guid id,
        CancellationToken cancellationToken
    );

    /// <summary>Reads the separately authorized meeting roster for the review.</summary>
    Task<ReviewMeetingAttendees> MeetingAttendeesAsync(
        Guid id,
        CancellationToken cancellationToken
    );

    /// <summary>Replaces the planned meeting attendees independently of formal review roles.</summary>
    Task<ReviewMeetingAttendees> ChangeMeetingAttendeesAsync(
        Guid id,
        ChangeReviewMeetingAttendees request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists published, active rubric choices for authorized review preparation without private roadmap data.</summary>
    Task<PagedResult<SkillSummary>> SkillsAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Reads a published rubric revision for review preparation.</summary>
    Task<SkillRevision> SkillAsync(string slug, int revision, CancellationToken cancellationToken);

    /// <summary>Creates an uninitiated preparation draft for an assigned employee.</summary>
    Task<PerformanceReviewDetail> CreateAsync(
        CreatePerformanceReview request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads stage-filtered content after current role, membership and trusted employee-link checks.</summary>
    Task<PerformanceReviewDetail> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Saves an incomplete draft and pins selected published rubric revisions.</summary>
    Task<PerformanceReviewDetail> SavePreparationAsync(
        Guid id,
        SaveReviewPreparation request,
        CancellationToken cancellationToken
    );

    /// <summary>Validates complete scope and live responsibilities, then explicitly starts the first stage.</summary>
    Task<PerformanceReviewDetail> InitiateAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Saves only the caller's open-stage contribution using its independent edit version.</summary>
    Task<PerformanceReviewDetail> SaveContributionAsync(
        Guid id,
        Guid participantId,
        SaveReviewContribution request,
        CancellationToken cancellationToken
    );

    /// <summary>Freezes the observed contribution and advances only after required submissions.</summary>
    Task<PerformanceReviewDetail> SubmitContributionAsync(
        Guid id,
        Guid participantId,
        SubmitReviewContribution request,
        CancellationToken cancellationToken
    );

    /// <summary>Saves a consolidation against exact scope and submitted source revisions.</summary>
    Task<PerformanceReviewDetail> SaveConsolidationAsync(
        Guid id,
        SaveReviewConsolidation request,
        CancellationToken cancellationToken
    );

    /// <summary>Checks coverage and source freshness before presenting the exact consolidation for final approval.</summary>
    Task<PerformanceReviewDetail> SubmitConsolidationAsync(
        Guid id,
        SubmitReviewConsolidation request,
        CancellationToken cancellationToken
    );

    /// <summary>Approves and closes, or returns the combined result without reopening participant submissions.</summary>
    Task<PerformanceReviewDetail> DecideAsync(
        Guid id,
        DecidePerformanceReview request,
        CancellationToken cancellationToken
    );

    /// <summary>Reopens selected skills for selected participants, preserving immutable prior submissions and unrelated work.</summary>
    Task<PerformanceReviewDetail> ReturnAsync(
        Guid id,
        ReturnReviewWork request,
        CancellationToken cancellationToken
    );

    /// <summary>Replaces an unavailable contributor explicitly, retaining their earlier submissions and return reason.</summary>
    Task<PerformanceReviewDetail> ReplaceParticipantAsync(
        Guid id,
        ReplaceReviewParticipant request,
        CancellationToken cancellationToken
    );

    /// <summary>Changes review coordinators and independent consolidation/approval responsibilities, preserving prior work and rejecting stale assignments.</summary>
    Task<PerformanceReviewDetail> ChangeResponsibilitiesAsync(
        Guid id,
        ChangeReviewResponsibilities request,
        CancellationToken cancellationToken
    );

    /// <summary>Adds an assessor to an existing stage without requiring item-by-item assignments.</summary>
    Task<PerformanceReviewDetail> AddAssessorAsync(
        Guid id,
        AddReviewAssessor request,
        CancellationToken cancellationToken
    );

    /// <summary>Retires a participant explicitly while preserving original submissions and valid remaining work.</summary>
    Task<PerformanceReviewDetail> RemoveParticipantAsync(
        Guid id,
        RemoveReviewParticipant request,
        CancellationToken cancellationToken
    );

    /// <summary>Adopts an explicitly revised published scope, preserving submitted definitions and invalidating affected work.</summary>
    Task<PerformanceReviewDetail> ChangeScopeAsync(
        Guid id,
        ChangeReviewScope request,
        CancellationToken cancellationToken
    );

    /// <summary>Includes newly available permitted source snapshots explicitly, without altering completed participant contributions.</summary>
    Task<PerformanceReviewDetail> IncludeSourcesAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Ends an unfinished review without releasing feedback or changing recognized levels.</summary>
    Task<PerformanceReviewDetail> CancelAsync(
        Guid id,
        CancelPerformanceReview request,
        CancellationToken cancellationToken
    );
}

public sealed record HistoricalSkillBaselineSource(
    string SourceName,
    DateOnly AssessedOn,
    string OriginalRating,
    string ConfirmedBy
);

public sealed record ConfirmedSkillLevel(
    string SkillSlug,
    string SkillName,
    int Revision,
    string? LevelKey,
    string? LevelLabel,
    bool IsWithdrawn,
    DateTimeOffset ConfirmedAt,
    Guid? ReviewId,
    HistoricalSkillBaselineSource? HistoricalBaseline = null
);

/// <summary>Provides recognized skill levels to admitted module consumers without exposing private assessment evidence.</summary>
/// <remarks>The caller must authorize the person's professional profile or review/development context. The projection is tenant-scoped, prefers explicit native review decisions per skill and falls back to independently confirmed historical baselines. A withdrawal never restores earlier standing. It neither writes Personnel data nor authorizes review-detail access.</remarks>
public interface IConfirmedSkillLevels
{
    /// <summary>Returns recognized full-skill levels and explicit native withdrawals with minimal provenance.</summary>
    Task<IReadOnlyList<ConfirmedSkillLevel>> ListAsync(
        Guid personId,
        CancellationToken cancellationToken
    );
}
