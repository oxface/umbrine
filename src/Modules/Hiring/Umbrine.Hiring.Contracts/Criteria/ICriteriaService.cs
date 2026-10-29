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
);

public sealed record CriterionDetail(
    Guid Id,
    string Slug,
    long Version,
    CriterionRevision? Draft,
    CriterionRevision? Published,
    IReadOnlyList<PublishedCriterionRevision> PublishedRevisions
);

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

public interface ICriteriaService
{
    Task<PagedResult<CriterionSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken token
    );
    Task<CriterionDetail> CreateAsync(CancellationToken token);
    Task<CriterionDetail> GetAsync(string slug, CancellationToken token);
    Task<CriterionRevision> RevisionAsync(string slug, int number, CancellationToken token);
    Task<CriterionDetail> SaveAsync(
        string slug,
        SaveCriterionDraft request,
        CancellationToken token
    );
    Task<CriterionDetail> PublishAsync(string slug, long expectedVersion, CancellationToken token);
    Task<CriterionDetail> ReviseAsync(string slug, long expectedVersion, CancellationToken token);
    Task<PagedResult<CriterionHistoryEntry>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken token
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
