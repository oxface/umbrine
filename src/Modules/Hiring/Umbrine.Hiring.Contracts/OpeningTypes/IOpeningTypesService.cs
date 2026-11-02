using System.Text.Json;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Contracts.OpeningTypes;

public static class OpeningTypePermissions
{
    public const string View = "hiring.opening-types.view";
    public const string Maintain = "hiring.opening-types.maintain";
}

public sealed record OpeningTypeCriterionReference(string CriterionSlug, int Revision);

public sealed record OpeningTypeDraft(
    string Name,
    string Description,
    string BackgroundNotes,
    IReadOnlyList<OpeningTypeCriterionReference> Criteria
)
{
    private readonly List<OpeningTypeCriterionReference> criteria = Criteria is null
        ? null!
        : Criteria.ToList();

    public IReadOnlyList<OpeningTypeCriterionReference> Criteria
    {
        get => criteria?.AsReadOnly()!;
        init => criteria = value is null ? null! : value.ToList();
    }

    private OpeningTypeDraft()
        : this("", "", "", new List<OpeningTypeCriterionReference>()) { }
}

public sealed record OpeningTypeCriterion(
    string CriterionSlug,
    int Revision,
    bool IsPublished,
    CriterionDraft Content
)
{
    private OpeningTypeCriterion()
        : this("", 0, false, null!) { }
}

public sealed record OpeningTypeRevision(
    int Number,
    OpeningTypeDraft Content,
    bool IsPublished,
    IReadOnlyList<OpeningTypeCriterion> Criteria
)
{
    private readonly List<OpeningTypeCriterion> criteria = Criteria is null
        ? null!
        : Criteria.ToList();

    public IReadOnlyList<OpeningTypeCriterion> Criteria
    {
        get => criteria?.AsReadOnly()!;
        init => criteria = value is null ? null! : value.ToList();
    }

    private OpeningTypeRevision()
        : this(0, null!, false, []) { }
}

public sealed record OpeningTypeSummary(
    string Slug,
    string Name,
    bool HasDraft,
    int? PublishedRevision
);

public sealed record PublishedOpeningTypeRevision(
    int Number,
    string Name,
    DateTimeOffset PublishedAt
);

public sealed record OpeningTypeDetail(
    string Slug,
    long Version,
    OpeningTypeRevision? Draft,
    OpeningTypeRevision? Published,
    IReadOnlyList<PublishedOpeningTypeRevision> PublishedRevisions
)
{
    /// <summary>Time of the latest saved draft change, from the transactional audit.</summary>
    public DateTimeOffset? DraftUpdatedAt { get; init; }
}

public sealed record SaveOpeningTypeDraft(OpeningTypeDraft Content, long ExpectedVersion);

public sealed record OpeningTypeVersion(long ExpectedVersion);

public sealed record OpeningTypeHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement Details
);

/// <summary>Manages Opening type definitions and their draft/published revisions in the current organization.</summary>
/// <remarks>Reads require viewing authority; writes require maintenance authority and commit their own business/audit transaction. Missing definitions throw the feature not-found exception; stale writes throw HiringConflictException.</remarks>
public interface IOpeningTypesService
{
    /// <summary>Returns a stable, filtered and sorted page of visible definitions.</summary>
    Task<PagedResult<OpeningTypeSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    );

    /// <summary>Creates an empty initial draft with no selected criteria.</summary>
    Task<OpeningTypeDetail> CreateAsync(CancellationToken cancellationToken);

    /// <summary>Returns the current draft, latest published revision and publication history for an existing definition.</summary>
    Task<OpeningTypeDetail> GetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Returns the exact selected revision; published revisions are immutable.</summary>
    Task<OpeningTypeRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    );

    /// <summary>Saves an incomplete current draft after checking the expected aggregate version.</summary>
    Task<OpeningTypeDetail> SaveDraftAsync(
        string slug,
        SaveOpeningTypeDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Publishes the current draft after validating content and published criterion dependencies.</summary>
    Task<OpeningTypeDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Starts a draft from the latest published revision; conflicts when a draft already exists.</summary>
    Task<OpeningTypeDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Returns a stable page of attributed accepted-change snapshots.</summary>
    Task<PagedResult<OpeningTypeHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class OpeningTypeNotFoundException : Exception;
