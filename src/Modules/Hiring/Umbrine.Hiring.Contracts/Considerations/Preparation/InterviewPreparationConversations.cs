using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Contracts.Considerations.Preparation;

public sealed record InterviewPreparationProposal(
    string Summary,
    IReadOnlyList<InterviewSectionSelection> Sections
)
{
    private readonly List<InterviewSectionSelection> sections = Sections is null
        ? null!
        : Sections.ToList();

    private InterviewPreparationProposal()
        : this("", []) { }

    public IReadOnlyList<InterviewSectionSelection> Sections
    {
        get => sections?.AsReadOnly()!;
        init => sections = value is null ? null! : value.ToList();
    }
}

public sealed record InterviewPreparationMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    InterviewPreparationProposal? Proposal
);

public sealed record InterviewPreparationConversation(
    Guid Id,
    long Version,
    long InputVersion,
    string Status,
    IReadOnlyList<InterviewPreparationMessage> Messages,
    InterviewPreparationProposal? Proposal,
    bool IsStale
)
{
    /// <summary>Explicit attending-person restriction; empty allows suggestions from the available Opening pool.</summary>
    public IReadOnlyList<Guid> ParticipantIds { get; init; } = [];
    public IReadOnlyList<PreparationMaterial> Materials { get; init; } = [];
    public IReadOnlyList<InterviewSectionFeasibility> Analysis { get; init; } = [];
}

public sealed record GenerateInterviewPreparationProposal(
    long ExpectedVersion,
    string Instruction,
    IReadOnlyList<Guid> ParticipantIds
);

public sealed record RefineInterviewPreparationProposal(
    long ExpectedVersion,
    long ConversationVersion,
    string Instruction,
    IReadOnlyList<Guid> ParticipantIds
);

public sealed record ApplyInterviewPreparationProposal(
    long ExpectedVersion,
    long ConversationVersion
);

public sealed record CloseInterviewPreparationConversation(long ConversationVersion);

public sealed record InterviewPreparationAssistanceStatus(bool IsAvailable);

/// <summary>Business context only. Library text is retrieved through scoped, read-only native tools.</summary>
public sealed record InterviewPreparationDraftInput(
    string CandidateName,
    CandidateContext Sources,
    CandidateBriefContent Brief,
    bool IsBriefStale,
    OpeningDetail Opening,
    InterviewPreparationDetail Preparation,
    IReadOnlyList<Guid> ParticipantIds,
    string Feedback,
    InterviewPreparationProposal? PreviousProposal = null
)
{
    public InterviewMethodContext Method { get; init; } = new("", "");
}

public sealed record InterviewPreparationReviewRequest(InterviewPreparationProposal Proposal);

/// <summary>Owns private native drafting/refinement and explicit preparation adoption for the current author.</summary>
/// <remarks>Requires accessible case maintenance and viewing of all preparation sources. Generation never changes
/// the saved guide or shared library. Apply rechecks versions and participant/material eligibility and commits
/// business state, attributable audit, visible history and the selected native checkpoint atomically.</remarks>
public interface IInterviewPreparationConversations
{
    Task<InterviewPreparationAssistanceStatus> GetAssistanceStatusAsync(
        CancellationToken cancellationToken
    );
    Task<InterviewPreparationConversation?> GetLatestConversationAsync(
        string considerationSlug,
        CancellationToken cancellationToken,
        int activityKey = 0
    );
    Task<InterviewPreparationConversation> GenerateProposalAsync(
        string considerationSlug,
        GenerateInterviewPreparationProposal request,
        CancellationToken cancellationToken,
        int activityKey = 0
    );
    Task<InterviewPreparationConversation> RefineProposalAsync(
        string considerationSlug,
        Guid conversationId,
        RefineInterviewPreparationProposal request,
        CancellationToken cancellationToken,
        int activityKey = 0
    );
    Task<InterviewPreparationDetail> ApplyProposalAsync(
        string considerationSlug,
        Guid conversationId,
        ApplyInterviewPreparationProposal request,
        CancellationToken cancellationToken,
        int activityKey = 0
    );
    Task<InterviewPreparationConversation> DiscardProposalAsync(
        string considerationSlug,
        Guid conversationId,
        CloseInterviewPreparationConversation request,
        CancellationToken cancellationToken,
        int activityKey = 0
    );
}
