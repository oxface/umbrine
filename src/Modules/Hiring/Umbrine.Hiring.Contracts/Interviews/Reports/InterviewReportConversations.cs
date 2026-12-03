using System.Text.Json.Serialization;
using Umbrine.Hiring.Contracts.InterviewMethods;

namespace Umbrine.Hiring.Contracts.Interviews.Reports;

public sealed record InterviewReportMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    InterviewReportContent? Proposal
);

public sealed record InterviewReportConversation(
    Guid Id,
    long Version,
    long InputVersion,
    string Status,
    IReadOnlyList<InterviewReportMessage> Messages,
    InterviewReportContent? Proposal,
    bool IsStale
);

public sealed record GenerateInterviewReportProposal(long ExpectedVersion, string Instruction);

[JsonConverter(typeof(JsonStringEnumConverter<InterviewReportRefinementScope>))]
public enum InterviewReportRefinementScope
{
    General = 1,
    SummaryLayout = 2,
    FindingsLayout = 3,
    ReportLayout = 4,
}

public sealed record RefineInterviewReportProposal(
    long ExpectedVersion,
    long ConversationVersion,
    string Instruction,
    InterviewReportRefinementScope Scope = InterviewReportRefinementScope.General
);

public sealed record ApplyInterviewReportProposal(long ExpectedVersion, long ConversationVersion);

public sealed record CloseInterviewReportConversation(long ConversationVersion);

public sealed record InterviewReportAssistanceStatus(bool IsAvailable);

public sealed record InterviewReportDraftInput(
    string CandidateName,
    string OpeningName,
    IReadOnlyList<InterviewCriterion> Criteria,
    IReadOnlyList<InterviewReportSource> Sources,
    InterviewReportContent CurrentDraft,
    string Feedback,
    InterviewReportContent? PreviousProposal = null
)
{
    public InterviewOverallRating? OverallRating { get; init; }
    public string ImpressionComment { get; init; } = "";
    public InterviewMethodContext Methods { get; init; } = new("", "");
    public string OpeningDescription { get; init; } = "";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? OverallSummaryFormat { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CriterionFindingFormat { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InterviewReportRefinementScope? LayoutScope { get; init; }
}

public sealed record InterviewReportReviewRequest(InterviewReportContent Proposal);

/// <summary>Private MAF drafting from this author's explicitly selected interview sources.</summary>
/// <remarks>All reads and writes reauthorize current session sharing. Only the current author's notes/transcript enter context;
/// no candidate-case or other assessor access is implied. Generation/refinement do not change the report. Apply checks business
/// and source versions and commits native checkpoint, transcript, private report and audit atomically. Recommendations are human-owned.</remarks>
public interface IInterviewReportConversations
{
    Task<InterviewReportAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    );
    Task<InterviewReportConversation?> GetLatestConversationAsync(
        string interviewSlug,
        CancellationToken cancellationToken
    );
    Task<InterviewReportConversation> GenerateProposalAsync(
        string interviewSlug,
        GenerateInterviewReportProposal request,
        CancellationToken cancellationToken
    );

    /// <summary>Refines the pending proposal without changing the saved report.</summary>
    /// <remarks>Layout-only scope is explicit for this turn and requires a current proposal and
    /// acknowledged saved sources. Incompatible findings are rejected before inference without
    /// changing the conversation. General refinement can reconcile differences or changed inputs.</remarks>
    Task<InterviewReportConversation> RefineProposalAsync(
        string interviewSlug,
        Guid conversationId,
        RefineInterviewReportProposal request,
        CancellationToken cancellationToken
    );
    Task<InterviewReportDetail> ApplyProposalAsync(
        string interviewSlug,
        Guid conversationId,
        ApplyInterviewReportProposal request,
        CancellationToken cancellationToken
    );
    Task<InterviewReportConversation> DiscardProposalAsync(
        string interviewSlug,
        Guid conversationId,
        CloseInterviewReportConversation request,
        CancellationToken cancellationToken
    );
}
