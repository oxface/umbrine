using System.Text.Json;
using Umbrine.Contracts;

namespace Umbrine.Hiring.Contracts.Criteria;

public static class HiringPermissions
{
    public const string View = "hiring.criteria.view";
    public const string Maintain = "hiring.criteria.maintain";
}

public sealed record CriterionSummary(
    string Slug,
    string Name,
    bool HasDraft,
    int? PublishedRevision
);

public sealed record CriterionRevision(
    int Number,
    CriterionDraft Content,
    string Context,
    bool IsPublished
)
{
    private CriterionRevision()
        : this(0, null!, "", false) { }
}

public sealed record CriterionDetail(
    Guid Id,
    string Slug,
    long Version,
    CriterionRevision? Draft,
    CriterionRevision? Published,
    IReadOnlyList<PublishedCriterionRevision> PublishedRevisions
)
{
    /// <summary>Time of the latest saved draft change, from the transactional audit.</summary>
    public DateTimeOffset? DraftUpdatedAt { get; init; }
}

public sealed record PublishedCriterionRevision(
    int Number,
    string Name,
    DateTimeOffset? PublishedAt
);

public sealed record SaveCriterionDraft(
    CriterionDraft Content,
    string Context,
    long ExpectedVersion
);

public sealed record CriterionVersion(long ExpectedVersion);

public sealed record CriterionHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement Details
);

/// <summary>Manages criterion definitions and their draft/published revisions in the current organization.</summary>
/// <remarks>Reads require viewing authority; writes require maintenance authority and commit their own business/audit transaction. Missing definitions throw the feature not-found exception; stale writes throw HiringConflictException.</remarks>
public interface ICriteriaService
{
    /// <summary>Returns a stable, filtered and sorted page of visible definitions.</summary>
    Task<PagedResult<CriterionSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    );

    /// <summary>Creates an empty initial draft using the organization defaults.</summary>
    Task<CriterionDetail> CreateAsync(CancellationToken cancellationToken);

    /// <summary>Returns the current draft, latest published revision and publication history for an existing definition.</summary>
    Task<CriterionDetail> GetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Returns the exact selected revision; published revisions are immutable.</summary>
    Task<CriterionRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    );

    /// <summary>Saves an incomplete current draft after checking the expected aggregate version.</summary>
    Task<CriterionDetail> SaveDraftAsync(
        string slug,
        SaveCriterionDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Publishes the current draft after validating content.</summary>
    Task<CriterionDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Starts a draft from the latest published revision; conflicts when a draft already exists.</summary>
    Task<CriterionDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Returns a stable page of attributed accepted-change snapshots.</summary>
    Task<PagedResult<CriterionHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class CriterionNotFoundException : Exception;

public sealed class HiringConflictException : Exception;

public sealed class HiringValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public sealed class AuthoringUnavailableException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
