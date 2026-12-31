using System.Text.Json;
using System.Text.Json.Serialization;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.Contracts.Openings;

public static class OpeningPermissions
{
    public const string View = "hiring.openings.view";
    public const string Maintain = "hiring.openings.maintain";
    public const string Review = "hiring.openings.review";
}

[JsonConverter(typeof(JsonStringEnumConverter<OpeningPriority>))]
public enum OpeningPriority
{
    Low = 1,
    Normal = 2,
    High = 3,
}

public sealed record OpeningTypeSelection(string Slug, int Revision);

public sealed record OpeningRequirementDraft(
    string CriterionSlug,
    string? TargetLevelKey,
    OpeningPriority? Priority,
    string AssessmentNotes,
    bool IsExcluded
)
{
    /// <summary>An explicit revision selection for this Opening's inherited criterion; null follows its Opening type.</summary>
    public int? RevisionOverride { get; init; }
}

public sealed record OpeningDraft(
    string Name,
    string Description,
    string BackgroundNotes,
    OpeningTypeSelection? OpeningType,
    IList<OpeningTypeCriterionReference> AdditionalCriteria,
    IList<OpeningRequirementDraft> Requirements
)
{
    /// <summary>Optional human-assigned requisition/reference code. AI adoption preserves this metadata.</summary>
    public string Code { get; init; } = "";

    // Native EF materialization needs an empty path for nested complex values/collections.
    private OpeningDraft()
        : this(
            "",
            "",
            "",
            null,
            new List<OpeningTypeCriterionReference>(),
            new List<OpeningRequirementDraft>()
        ) { }
}

public sealed record OpeningCriterionSource(
    string CriterionSlug,
    int Revision,
    bool IsInherited,
    bool IsPublished,
    CriterionDraft Content
);

public sealed record OpeningSource(
    string? TypeName,
    int? TypeRevision,
    bool TypeIsPublished,
    IReadOnlyList<OpeningCriterionSource> Criteria
);

public sealed record OpeningDetail(
    string Slug,
    long Version,
    OpeningDraft Draft,
    string SourceVersion,
    OpeningSource Source
);

public sealed record OpeningSummary(string Slug, string Name)
{
    public string Code { get; init; } = "";
}

public sealed record SaveOpeningDraft(
    OpeningDraft Content,
    long ExpectedVersion,
    string ExpectedSourceVersion
);

/// <summary>One attributable event in an Opening's history.</summary>
/// <param name="Details">The event snapshot, or <see langword="null"/> when the caller may see that the event
/// happened but lacks the separate permission that guards its recorded content.</param>
public sealed record OpeningHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement? Details
);

/// <summary>Owns organization-scoped Opening preparation, its live source revisions and audit history.</summary>
/// <remarks>Reads require Opening viewing and source viewing; writes require Opening maintenance.
/// Mutations commit their own transaction. Version/source conflicts preserve saved data.
/// Opening preparation does not publish library definitions or start a candidate pipeline.</remarks>
public interface IOpeningsService
{
    Task<PagedResult<OpeningSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    );
    Task<OpeningDetail> CreateAsync(CancellationToken cancellationToken);
    Task<OpeningDetail> GetAsync(string slug, CancellationToken cancellationToken);
    Task<OpeningDetail> SaveDraftAsync(
        string slug,
        SaveOpeningDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Pages the Opening's attributable history, newest first.</summary>
    /// <remarks>Requires Opening, criterion and Opening-type viewing. Interviewer-pool events keep their event,
    /// actor and time for every Opening history reader, but carry details only when the caller can currently
    /// view the interviewer registry, like the live pool read.</remarks>
    Task<PagedResult<OpeningHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class OpeningNotFoundException : Exception;
