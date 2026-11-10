using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewMethods;

namespace Umbrine.Hiring.Contracts.InterviewContent;

public sealed record InterviewContentBatchProposal(IReadOnlyList<InterviewContentProposal> Items)
{
    private readonly List<InterviewContentProposal> items = Items is null ? null! : Items.ToList();

    private InterviewContentBatchProposal()
        : this([]) { }

    public IReadOnlyList<InterviewContentProposal> Items
    {
        get => items?.AsReadOnly()!;
        init => items = value is null ? null! : value.ToList();
    }
}

public sealed record GenerateInterviewContentBatch(
    string CriterionSlug,
    int Revision,
    InterviewContentKind Kind,
    int Count,
    string Notes,
    string Instruction
)
{
    public string? TechnologyContext { get; init; }
}

public sealed record RefineInterviewContentBatch(long ExpectedVersion, string Instruction);

public sealed record ApplyInterviewContentBatch(
    long ExpectedVersion,
    IReadOnlyList<int> SelectedIndices
);

public sealed record CloseInterviewContentBatch(long ExpectedVersion, string Reason = "");

public sealed record InterviewContentBatchMessage(
    Guid Id,
    string Role,
    string Text,
    DateTimeOffset At,
    InterviewContentBatchProposal? Proposal
);

public sealed record InterviewContentBatch(
    Guid Id,
    long Version,
    string CriterionSlug,
    int Revision,
    InterviewContentKind Kind,
    int Count,
    string Notes,
    string Status,
    InterviewContentBatchProposal? Proposal,
    IReadOnlyList<InterviewContentBatchMessage> Messages,
    IReadOnlyList<InterviewContentCreatedDraft> CreatedDrafts,
    bool IsStale
)
{
    public string? TechnologyContext { get; init; }
}

public sealed record InterviewContentCreatedDraft(string Slug, string Name);

public sealed record InterviewContentBatchInput(
    string Notes,
    InterviewContentKind Kind,
    int Count,
    IReadOnlyList<InterviewCriterionSource> Criteria,
    string Feedback,
    InterviewContentAvoidanceContext Library,
    InterviewContentBatchProposal? CurrentDraft = null
)
{
    public string? TechnologyContext { get; init; }
    public InterviewMethodContext Method { get; init; } = new("", "");
}

public sealed record InterviewContentBatchReviewRequest(InterviewContentBatchProposal Proposal);

/// <summary>Owns private criterion-scoped bulk authoring, durable refinement and explicit selected-draft adoption.</summary>
/// <remarks>All operations require content maintenance and criterion viewing. Only the current author may inspect or resume a batch.
/// Apply locks the scoped source/library, rechecks versions and commits selected drafts, exclusions, audit and native state atomically.
/// Unselected or explicitly discarded proposals become reversible personal exclusions. No operation publishes generated drafts.</remarks>
public interface IInterviewContentBatches
{
    Task<InterviewContentBatch?> GetLatestAsync(
        string criterionSlug,
        CancellationToken cancellationToken
    );
    Task<InterviewContentBatch> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<InterviewContentBatch> GenerateAsync(
        GenerateInterviewContentBatch request,
        CancellationToken cancellationToken
    );
    Task<InterviewContentBatch> RefineAsync(
        Guid id,
        RefineInterviewContentBatch request,
        CancellationToken cancellationToken
    );
    Task<InterviewContentBatch> ApplyAsync(
        Guid id,
        ApplyInterviewContentBatch request,
        CancellationToken cancellationToken
    );
    Task<InterviewContentBatch> DiscardAsync(
        Guid id,
        CloseInterviewContentBatch request,
        CancellationToken cancellationToken
    );
}
