using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed class PerformanceReview
{
    public Guid OrganizationId { get; set; }
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public string PersonSlug { get; set; } = "";
    public string PersonName { get; set; } = "";
    public long Version { get; set; } = 1;
    public PerformanceReviewState State { get; private set; } = PerformanceReviewState.Draft;
    public string Title { get; set; } = "";
    public string Reason { get; set; } = "";
    public bool IsPartial { get; set; }
    public bool EmployeePreparationPrivate { get; set; }
    public DateOnly? DueOn { get; set; }
    public JsonDocument? ExperiencePolicy { get; set; }
    public JsonDocument? CurrentProfile { get; set; }
    public JsonDocument? TargetProfile { get; set; }
    public Guid? ConsolidatorUserId { get; set; }
    public Guid? ApproverUserId { get; set; }
    public Guid[] CoordinatorUserIds { get; set; } = [];
    public Guid[] MeetingAttendeeUserIds { get; private set; } = [];
    public long MeetingAttendanceVersion { get; private set; }
    public int ActiveStage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public long SourceVersion { get; set; }
    public long ConsolidationVersion { get; set; }
    public long DecisionWorkVersion { get; private set; }
    public string OverallConclusion { get; set; } = "";
    public string ConsolidationInputStamp { get; set; } = "";
    public List<ReviewStageRow> Stages { get; set; } = [];
    public List<ReviewParticipantRow> Participants { get; set; } = [];
    public List<ReviewScopeRow> Skills { get; set; } = [];
    public List<ReviewConsolidatedFindingRow> Findings { get; set; } = [];

    internal void MoveTo(PerformanceReviewState state)
    {
        if (
            state != State
            && state
                is PerformanceReviewState.Consolidating
                    or PerformanceReviewState.AwaitingApproval
        )
            DecisionWorkVersion++;

        State = state;
    }

    internal void AssignDecisionMakers(Guid consolidator, Guid approver)
    {
        if (
            (State == PerformanceReviewState.Consolidating && ConsolidatorUserId != consolidator)
            || (State == PerformanceReviewState.AwaitingApproval && ApproverUserId != approver)
        )
            DecisionWorkVersion++;

        ConsolidatorUserId = consolidator;
        ApproverUserId = approver;
    }

    internal void EnsureVersion(long expected)
    {
        if (Version != expected)
            throw new GrowthConflictException();
    }

    internal bool ChangeMeetingAttendees(Guid[] attendees, long expectedVersion)
    {
        RequireOpen();
        if (expectedVersion != MeetingAttendanceVersion)
            throw new GrowthConflictException();

        if (MeetingAttendeeUserIds.SequenceEqual(attendees))
            return false;

        MeetingAttendeeUserIds = attendees;
        MeetingAttendanceVersion++;
        return true;
    }

    internal void RequireOpen()
    {
        if (State is PerformanceReviewState.Closed or PerformanceReviewState.Cancelled)
            throw new GrowthConflictException();
    }
}

internal sealed class ReviewStageRow
{
    public Guid OrganizationId { get; set; }
    public Guid ReviewId { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int Position { get; set; }
    public bool IsClosed { get; set; }
    public bool WasDisclosed { get; set; }
    public Guid[] DisclosedSubmissionIds { get; set; } = [];
}

internal sealed class ReviewScopeRow
{
    public Guid OrganizationId { get; set; }
    public Guid ReviewId { get; set; }
    public string SkillSlug { get; set; } = "";
    public Guid SkillId { get; set; }
    public int Revision { get; set; }
    public string Name { get; set; } = "";
    public string TargetLevelKey { get; set; } = "";
    public string[] PointKeys { get; set; } = [];
    public JsonDocument Definition { get; set; } = null!;
    public JsonDocument Classification { get; set; } = null!;

    internal ReviewSkillScope ToDetail() =>
        new(
            SkillSlug,
            Revision,
            Name,
            TargetLevelKey,
            PointKeys.ToArray(),
            Definition.Deserialize<SkillDraft>()!,
            Classification.Deserialize<SkillTag[]>()!
        );
}

internal sealed class ReviewParticipantRow
{
    public Guid OrganizationId { get; set; }
    public Guid ReviewId { get; set; }
    public Guid Id { get; set; }
    public string StageKey { get; set; } = "";
    public Guid UserId { get; set; }
    public string Name { get; set; } = "";
    public bool Required { get; set; }
    public bool IsActive { get; set; } = true;
    public long Version { get; set; } = 1;
    public bool NeedsRevision { get; set; }
    public bool AfterDisclosure { get; set; }
    public bool IsSelfAssessment { get; set; }
    public string[] RequestedSkills { get; set; } = [];
    public Guid? SubmissionId { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? ActionableAt { get; set; }
    public bool ActionabilityPending { get; set; } = true;
    public string OverallConclusion { get; set; } = "";
    public List<ReviewDraftFindingRow> Findings { get; set; } = [];

    internal ReviewContributionContent Content() =>
        new(Findings.Select(x => x.ToDetail()).ToArray(), OverallConclusion);
}

internal abstract class ReviewFindingRow
{
    public string SkillSlug { get; set; } = "";
    public ReviewFindingOutcome Outcome { get; set; }
    public string? LevelKey { get; set; }
    public string Narrative { get; set; } = "";
    public string[] AssessedPointKeys { get; set; } = [];
    public string DeferralReason { get; set; } = "";
    public ReviewLevelDecision LevelDecision { get; set; } = ReviewLevelDecision.Retain;

    public ReviewFindingBasis Basis { get; set; } = ReviewFindingBasis.NewAssessment;
    public Guid? PriorSourceId { get; set; }
    public JsonDocument? ExperienceConfirmation { get; set; }

    internal ReviewSkillFinding ToDetail() =>
        new(
            SkillSlug,
            Outcome,
            LevelKey,
            Narrative,
            AssessedPointKeys.ToArray(),
            DeferralReason,
            LevelDecision,
            Basis,
            PriorSourceId,
            ExperienceConfirmation?.Deserialize<ReviewExperienceConfirmation>()
        );

    internal void Set(ReviewSkillFinding value)
    {
        Outcome = value.Outcome;
        LevelKey = value.LevelKey;
        Narrative = value.Narrative;
        AssessedPointKeys = value.AssessedPointKeys.ToArray();
        DeferralReason = value.DeferralReason;
        LevelDecision = value.LevelDecision;
        Basis = value.Basis;
        PriorSourceId = value.PriorSourceId;
        ExperienceConfirmation = value.ExperienceConfirmation is null
            ? null
            : JsonSerializer.SerializeToDocument(value.ExperienceConfirmation);
    }
}

internal sealed class ReviewDraftFindingRow : ReviewFindingRow
{
    public Guid OrganizationId { get; set; }
    public Guid ParticipantId { get; set; }
}

internal sealed class ReviewConsolidatedFindingRow : ReviewFindingRow
{
    public Guid OrganizationId { get; set; }
    public Guid ReviewId { get; set; }
}

// Versioned, immutable submissions retain the exact draft and disclosure context approved by their author.
internal sealed class ReviewSubmissionRow
{
    public Guid OrganizationId { get; set; }
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid UserId { get; set; }
    public long Version { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public bool AfterDisclosure { get; set; }
    public JsonDocument Content { get; set; } = null!;
    public JsonDocument Scope { get; set; } = null!;
}

internal sealed class ReviewEventRow
{
    public Guid OrganizationId { get; set; }
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public Guid ActorUserId { get; set; }
    public string ActorName { get; set; } = "";
    public string Action { get; set; } = "";
    public string Reason { get; set; } = "";
    public Guid[] ParticipantIds { get; set; } = [];
    public string[] SkillSlugs { get; set; } = [];
}

internal sealed class ReviewLevelOutcomeRow
{
    public Guid OrganizationId { get; set; }
    public Guid ReviewId { get; set; }
    public Guid PersonId { get; set; }
    public string SkillSlug { get; set; } = "";
    public string SkillName { get; set; } = "";
    public int Revision { get; set; }
    public string? LevelKey { get; set; }
    public string? LevelLabel { get; set; }
    public bool IsWithdrawn { get; set; }
    public DateTimeOffset ConfirmedAt { get; set; }
}

internal sealed class ReviewSourceRow
{
    public Guid OrganizationId { get; set; }
    public Guid ReviewId { get; set; }
    public Guid Id { get; set; }
    public string OriginKey { get; set; } = "";
    public JsonDocument Content { get; set; } = null!;
}
