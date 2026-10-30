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
);

public sealed record OpeningTypeCriterion(
    string CriterionSlug,
    int Revision,
    bool IsPublished,
    CriterionDraft Content
);

public sealed record OpeningTypeRevision(
    int Number,
    OpeningTypeDraft Content,
    bool IsPublished,
    IReadOnlyList<OpeningTypeCriterion> Criteria
);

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
);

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

public interface IOpeningTypesService
{
    Task<PagedResult<OpeningTypeSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken token
    );
    Task<OpeningTypeDetail> CreateAsync(CancellationToken token);
    Task<OpeningTypeDetail> GetAsync(string slug, CancellationToken token);
    Task<OpeningTypeRevision> RevisionAsync(string slug, int number, CancellationToken token);
    Task<OpeningTypeDetail> SaveAsync(
        string slug,
        SaveOpeningTypeDraft request,
        CancellationToken token
    );
    Task<OpeningTypeDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken token
    );
    Task<OpeningTypeDetail> ReviseAsync(string slug, long expectedVersion, CancellationToken token);
    Task<PagedResult<OpeningTypeHistoryEntry>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken token
    );
}

public sealed class OpeningTypeNotFoundException : Exception;
