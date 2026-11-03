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
);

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
    int? PublishedRevision
);

public sealed record InterviewContentDetail(
    Guid Id,
    string Slug,
    long Version,
    InterviewContentRevision? Draft,
    InterviewContentRevision? Published,
    IReadOnlyList<PublishedInterviewContentRevision> PublishedRevisions,
    string SourceVersion,
    IReadOnlyList<InterviewCriterionSource> Sources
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
    Task<PagedResult<InterviewContentSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        InterviewContentKind? kind,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    );
    Task<InterviewContentDetail> CreateAsync(
        InterviewContentKind kind,
        CancellationToken cancellationToken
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
