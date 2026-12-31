using System.Text.Json;
using System.Text.Json.Serialization;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Contracts.InterviewContent;

public static class InterviewContentPermissions
{
    public const string View = "hiring.interview-content.view";
    public const string Maintain = "hiring.interview-content.maintain";
}

[JsonConverter(typeof(JsonStringEnumConverter<InterviewContentKind>))]
public enum InterviewContentKind
{
    Question = 1,
    PracticalExercise = 2,
}

public sealed record InterviewContentText(
    string Name,
    string Prompt,
    string Concepts,
    string PositiveSignals,
    string RedFlags,
    string FollowUps
)
{
    /// <summary>Estimated active discussion/exercise minutes; null means unknown, not zero.</summary>
    public int? EstimatedMinutes { get; init; }

    /// <summary>Optional implementation context, such as .NET or Kubernetes; descriptive, not a qualification rule.</summary>
    public string? TechnologyContext { get; init; }
}

/// <summary>Answer evidence and follow-up probes for one rubric level; never a question score.</summary>
public sealed record InterviewLevelGuidance(string LevelKey, string Signals, string FollowUps);

public sealed record InterviewCriterionReference(
    string CriterionSlug,
    int Revision,
    IReadOnlyList<InterviewLevelGuidance> LevelGuidance
)
{
    private readonly List<InterviewLevelGuidance> levelGuidance = LevelGuidance is null
        ? null!
        : LevelGuidance.ToList();

    private InterviewCriterionReference()
        : this("", 1, []) { }

    public IReadOnlyList<InterviewLevelGuidance> LevelGuidance
    {
        get => levelGuidance?.AsReadOnly()!;
        init => levelGuidance = value is null ? null! : value.ToList();
    }
}

/// <summary>Editable text and guidance for the already selected Criterion revisions.</summary>
public sealed record InterviewContentProposal(
    InterviewContentText Text,
    IReadOnlyList<InterviewCriterionReference> Criteria
)
{
    private readonly List<InterviewCriterionReference> criteria = Criteria is null
        ? null!
        : Criteria.ToList();

    private InterviewContentProposal()
        : this(new("", "", "", "", "", ""), []) { }

    public IReadOnlyList<InterviewCriterionReference> Criteria
    {
        get => criteria?.AsReadOnly()!;
        init => criteria = value is null ? null! : value.ToList();
    }
}

public sealed record InterviewContentDraft(
    InterviewContentKind Kind,
    InterviewContentText Text,
    IReadOnlyList<InterviewCriterionReference> Criteria
)
{
    private readonly List<InterviewCriterionReference> criteria = Criteria is null
        ? null!
        : Criteria.ToList();

    private InterviewContentDraft()
        : this(InterviewContentKind.Question, new("", "", "", "", "", ""), []) { }

    public IReadOnlyList<InterviewCriterionReference> Criteria
    {
        get => criteria?.AsReadOnly()!;
        init => criteria = value is null ? null! : value.ToList();
    }
}

public sealed record InterviewCriterionSource(
    string CriterionSlug,
    int Revision,
    bool IsPublished,
    CriterionDraft Content,
    IReadOnlyList<InterviewLevelGuidance> LevelGuidance
);

public sealed record InterviewContentRevision(
    int Number,
    InterviewContentDraft Content,
    string Context,
    bool IsPublished,
    DateTimeOffset? PublishedAt
);

public sealed record PublishedInterviewContentRevision(
    int Number,
    string Name,
    DateTimeOffset? PublishedAt
);

public sealed record InterviewContentSummary(
    string Slug,
    string Name,
    InterviewContentKind Kind,
    bool HasDraft,
    int? PublishedRevision,
    bool IsArchived
);

/// <summary>A criterion with counts of its current visible content items, irrespective of linked rubric revision.</summary>
public sealed record InterviewContentCriterionSummary(
    string Slug,
    string Name,
    bool HasDraft,
    int? PublishedRevision,
    int QuestionCount,
    int ExerciseCount
);

public sealed record InterviewContentDetail(
    Guid Id,
    string Slug,
    long Version,
    InterviewContentRevision? Draft,
    InterviewContentRevision? Published,
    IReadOnlyList<PublishedInterviewContentRevision> PublishedRevisions,
    string SourceVersion,
    IReadOnlyList<InterviewCriterionSource> Sources,
    bool IsArchived,
    bool IsExcluded
);

public sealed record SaveInterviewContentDraft(
    InterviewContentDraft Content,
    string Context,
    long ExpectedVersion
);

public sealed record PublishInterviewContent(long ExpectedVersion, string ExpectedSourceVersion);

public sealed record InterviewContentVersion(long ExpectedVersion);

public sealed record InterviewContentHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement Details
);

/// <summary>Owns reusable questions and practical exercises in the current organization.</summary>
/// <remarks>Reads require content viewing and selected Criterion viewing. Writes require content maintenance.
/// Mutations own their transaction, optimistic checks and audit; publication locks Criterion sources and requires published references.
/// Published revisions are immutable. Creating a revision never changes a consumer's selected revision.</remarks>
public interface IInterviewContentService
{
    /// <summary>Lists criteria with active question/exercise counts, excluding the current author's hidden content.</summary>
    /// <remarks>Each content item counts once using its working revision; drafts and published items are included.</remarks>
    Task<PagedResult<InterviewContentCriterionSummary>> ListCriteriaAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    );
    Task<PagedResult<InterviewContentSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        InterviewContentKind? kind,
        string? sort,
        bool descending,
        CancellationToken cancellationToken,
        string? criterionSlug = null
    );
    Task<InterviewContentRemoval> RemoveAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );
    Task<InterviewContentDetail> RestoreAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );
    Task<InterviewContentDetail> CreateAsync(
        InterviewContentKind kind,
        CancellationToken cancellationToken,
        InterviewCriterionReference? criterion = null
    );
    Task<InterviewContentDetail> GetAsync(string slug, CancellationToken cancellationToken);
    Task<InterviewContentRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    );
    Task<InterviewContentDetail> SaveDraftAsync(
        string slug,
        SaveInterviewContentDraft request,
        CancellationToken cancellationToken
    );
    Task<InterviewContentDetail> PublishAsync(
        string slug,
        PublishInterviewContent request,
        CancellationToken cancellationToken
    );
    Task<InterviewContentDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );
    Task<PagedResult<InterviewContentHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class InterviewContentNotFoundException : Exception;

[JsonConverter(typeof(JsonStringEnumConverter<InterviewContentRemovalKind>))]
public enum InterviewContentRemovalKind
{
    Deleted = 1,
    Archived = 2,
}

public sealed record InterviewContentRemoval(InterviewContentRemovalKind Kind);

/// <summary>An author's complete exclusion snapshot supplied as assistance avoidance context.</summary>
/// <remarks>Built only after the author's selected criterion sources resolve; the exclusion list
/// returns <see cref="InterviewContentExclusionEntry"/> instead.</remarks>
public sealed record InterviewContentExclusion(
    Guid Id,
    InterviewContentProposal Content,
    string Reason,
    DateTimeOffset CreatedAt
);

public sealed record ExcludeInterviewContent(long ExpectedVersion, string Reason);

/// <summary>One of the current author's private exclusions as listed back to that author.</summary>
/// <param name="Content">The retained snapshot, or null when it links criteria the author can no
/// longer view. The entry then remains identifiable and restorable with the author's own reason.</param>
public sealed record InterviewContentExclusionEntry(
    Guid Id,
    InterviewContentProposal? Content,
    string Reason,
    DateTimeOffset CreatedAt
);

/// <summary>Owns reversible private exclusions for the current human in this organization.</summary>
/// <remarks>Viewing authority is required. Reads and restoration never expose another author's entries.
/// Saved content remains shared; exclusion records retain rejected content even when an unused item is removed.
/// An exclusion is never an alternate read path: excluding saved content requires the same linked
/// Criterion authority as reading its working revision, and listed snapshots that link criteria are
/// withheld while the author cannot view criteria.</remarks>
public interface IInterviewContentExclusions
{
    Task<PagedResult<InterviewContentExclusionEntry>> ListAsync(
        PageRequest page,
        string? criterionSlug,
        CancellationToken cancellationToken
    );
    Task ExcludeAsync(
        string slug,
        ExcludeInterviewContent request,
        CancellationToken cancellationToken
    );
    Task RestoreAsync(Guid exclusionId, CancellationToken cancellationToken);
}

public sealed record InterviewContentLibraryEntry(
    string Slug,
    InterviewContentProposal Content,
    bool IsArchived = false
);

public sealed record InterviewContentAvoidanceContext(
    IReadOnlyList<InterviewContentLibraryEntry> Existing,
    IReadOnlyList<InterviewContentExclusion> Excluded
);
