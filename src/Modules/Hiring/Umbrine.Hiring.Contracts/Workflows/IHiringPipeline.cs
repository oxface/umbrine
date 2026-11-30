using System.Text.Json.Serialization;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Hiring.Contracts.Workflows;

[JsonConverter(typeof(JsonStringEnumConverter<HiringPipelineAction>))]
public enum HiringPipelineAction
{
    Advance = 1,
    Hold = 2,
    Resume = 3,
    Decline = 4,
    Withdraw = 5,
    Approve = 6,
    Clarify = 7,
    SendOffer = 8,
    AcceptOffer = 9,
    ConfirmHire = 10,
    DeclineOffer = 11,
    KeepPriorDecision = 12,
    DeclineAfterCorrection = 13,
}

[JsonConverter(typeof(JsonStringEnumConverter<HiringPipelineState>))]
public enum HiringPipelineState
{
    Active = 1,
    Held = 2,
    Declined = 3,
    Withdrawn = 4,
    Hired = 5,
}

[JsonConverter(typeof(JsonStringEnumConverter<HiringOfferState>))]
public enum HiringOfferState
{
    Sent = 1,
    Accepted = 2,
    Declined = 3,
    Withdrawn = 4,
}

public sealed record HiringWorkflowMember(Guid Id, string Name, bool CanApprove = false);

public sealed record AssignHiringStage(
    long ExpectedVersion,
    IReadOnlyList<Guid> ApproverIds,
    IReadOnlyList<HiringAssessmentAssignment> Assessments,
    string Reason
);

public sealed record HiringAssessmentAssignment(
    int InterviewPosition,
    string SessionSlug,
    IReadOnlyList<Guid> AssessorIds
);

public sealed record RecordHiringPipelineAction(
    long ExpectedVersion,
    HiringPipelineAction Action,
    string Reason,
    string? EvidenceVersion,
    DateOnly? StartDate,
    string? ExternalReference,
    string? HandoffNotes = null
);

public sealed record HiringPipelineReport(
    Guid PublicationId,
    Guid AuthorId,
    int StagePosition,
    int InterviewPosition,
    int Revision,
    string Summary,
    InterviewOverallRating OverallRating
)
{
    public IReadOnlyList<HiringPipelineFinding> Findings { get; init; } = [];
}

public sealed record HiringPipelineFinding(
    string Criterion,
    string? Level,
    string Evidence,
    string Comment,
    string? RequirementGap
);

public sealed record HiringPipelineEvent(
    int StagePosition,
    HiringPipelineAction Action,
    Guid ActorId,
    DateTimeOffset OccurredAt,
    string Reason
);

/// <summary>Notes explicitly shared when a coordinator advances a candidate.</summary>
public sealed record HiringStageHandoff(string StageName, string Notes);

public sealed record HiringPipelineDetail(
    string ConsiderationSlug,
    long Version,
    HiringWorkflowTemplate Template,
    int StagePosition,
    HiringPipelineState State,
    Guid CoordinatorId,
    HiringOfferState? Offer,
    DateOnly? StartDate,
    string ExternalReference,
    IReadOnlyList<Guid> AssignedApprovers,
    IReadOnlyList<Guid> CurrentApprovals,
    IReadOnlyList<HiringAssessmentAssignment> Assessments,
    bool ReportsReady,
    bool CorrectionPending,
    bool ClarificationPending,
    IReadOnlyList<HiringWorkflowMember> StagePeople,
    string EvidenceVersion,
    IReadOnlyList<HiringPipelineReport> Reports,
    IReadOnlyList<HiringPipelineReport> PriorReports,
    IReadOnlyList<HiringStageHandoff> StageHandoffs,
    IReadOnlyList<HiringPipelineEvent> History,
    IReadOnlyList<HiringPipelineAction> AvailableActions
)
{
    public IReadOnlyList<Guid> ApproversMissingAccess { get; init; } = [];
    public IReadOnlyList<string> OpenableInterviewSlugs { get; init; } = [];
    public bool EmploymentRecorded { get; init; }
}

/// <summary>Coordinates one candidate's staged work against the Opening's adopted workflow.</summary>
/// <remarks>Case admission, current permissions and assignments are checked at each read and transition.</remarks>
public interface IHiringPipeline
{
    Task<IReadOnlyList<HiringWorkflowMember>> ListMembersAsync(CancellationToken cancellationToken);

    Task<HiringPipelineDetail?> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    );

    Task<HiringPipelineDetail> BeginAsync(
        string considerationSlug,
        int expectedTemplateRevision,
        long expectedPlanVersion,
        CancellationToken cancellationToken
    );

    Task<HiringPipelineDetail> AssignAsync(
        string considerationSlug,
        AssignHiringStage request,
        CancellationToken cancellationToken
    );

    Task<HiringPipelineDetail> RecordAsync(
        string considerationSlug,
        RecordHiringPipelineAction request,
        CancellationToken cancellationToken
    );
}
