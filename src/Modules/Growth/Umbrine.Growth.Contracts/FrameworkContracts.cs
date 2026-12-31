using System.Text.Json;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public static class GrowthPermissions
{
    public const string ManageOwnRoadmap = "growth.roadmap.manage-own";
    public const string CoordinateMentoring = "growth.mentoring.coordinate";
    public const string ViewAssignedRoadmaps = "growth.roadmap.view-assigned";
    public const string ApproveAssignedObjectives = "growth.objective.approve-assigned";
    public const string ViewFramework = "growth.framework.view";
    public const string MaintainFramework = "growth.framework.maintain";
}

public sealed record GrowthVersion(long ExpectedVersion);

public sealed record RubricPointDraft(string Key, string Description, decimal? RequiredXp);

public sealed record SkillLevelDraft(
    string Key,
    string Label,
    string Description,
    IReadOnlyList<RubricPointDraft> Points,
    bool IncludesLowerLevels = true,
    string LowerLevelExceptions = ""
);

public sealed record SkillDraft(
    string Name,
    string Description,
    IReadOnlyList<SkillLevelDraft> Levels
);

public sealed record SkillRevision(int Number, SkillDraft Content, bool IsPublished);

public sealed record SkillSummary(
    string Slug,
    string Name,
    bool HasDraft,
    int? PublishedRevision,
    long Version,
    bool IsArchived
);

public sealed record SkillDetail(
    Guid Id,
    string Slug,
    long Version,
    SkillRevision? Draft,
    SkillRevision? Published,
    IReadOnlyList<int> PublishedRevisions,
    IReadOnlyList<Guid> TagIds,
    bool IsArchived
);

public sealed record SaveSkillDraft(SkillDraft Content, long ExpectedVersion);

public sealed record SetSkillTags(IReadOnlyList<Guid> TagIds, long ExpectedVersion);

public sealed record SkillTag(Guid Id, string Name, string Group, long Version);

public sealed record SaveSkillTag(string Name, string Group, long ExpectedVersion);

public sealed record CreateSkillTag(string Name, string Group);

public sealed record ProfileRequirement(string SkillSlug, int Revision, string LevelKey);

/// <summary>A pinned requirement with the exact skill name and level label of its published skill revision.</summary>
/// <remarks>Resolved by the server from persisted requirement rows; write shapes stay label-free.</remarks>
public sealed record ProfileRequirementDetail(
    string SkillSlug,
    int Revision,
    string LevelKey,
    string SkillName,
    string LevelLabel
);

public sealed record TargetProfileDraft(
    string Name,
    string Description,
    IReadOnlyList<ProfileRequirement> Requirements
);

/// <summary>One profile revision; <see cref="Requirements"/> resolves <see cref="TargetProfileDraft.Requirements"/> in the same order.</summary>
public sealed record TargetProfileRevision(
    int Number,
    TargetProfileDraft Content,
    bool IsPublished,
    IReadOnlyList<ProfileRequirementDetail> Requirements
);

public sealed record TargetProfileSummary(
    string Slug,
    string Name,
    bool HasDraft,
    int? PublishedRevision
);

public sealed record TargetProfileDetail(
    Guid Id,
    string Slug,
    long Version,
    TargetProfileRevision? Draft,
    TargetProfileRevision? Published,
    IReadOnlyList<int> PublishedRevisions
);

public sealed record SaveTargetProfileDraft(TargetProfileDraft Content, long ExpectedVersion);

/// <summary>One attributable accepted change, without its retained snapshot.</summary>
public sealed record GrowthHistorySummary(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion
);

/// <summary>One attributable accepted change with its full retained snapshot.</summary>
public sealed record GrowthHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement Details
);

/// <summary>Maintains organization-owned skill definitions, immutable rubric revisions and live classification.</summary>
/// <remarks>Reads require framework view or maintenance permission; writes require maintenance permission. Operations commit their own atomic business/audit transaction and reject stale aggregate versions.</remarks>
public interface ISkills
{
    /// <summary>Returns a stable authorized page; tags are ORed within a group and ANDed across groups.</summary>
    Task<PagedResult<SkillSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        Guid[]? tagIds,
        CancellationToken cancellationToken,
        string? sort = null,
        bool descending = false
    );

    /// <summary>Creates an incomplete draft with editable default proficiency labels.</summary>
    Task<SkillDetail> CreateAsync(CancellationToken cancellationToken);

    /// <summary>Returns the draft, current published revision and historical revision numbers.</summary>
    Task<SkillDetail> GetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Loads an exact revision without adopting newer definitions.</summary>
    Task<SkillRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    );

    /// <summary>Saves incomplete content verbatim after checking its version; stored source provenance is preserved and never returned.</summary>
    Task<SkillDetail> SaveDraftAsync(
        string slug,
        SaveSkillDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Validates and publishes the current draft without changing existing consumers.</summary>
    Task<SkillDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Starts a draft from the latest published revision; an existing draft is a conflict.</summary>
    Task<SkillDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Archives a published skill from active discovery while retaining all revisions and references. Requires maintenance authority, the observed version and atomic audit.</summary>
    Task<SkillDetail> ArchiveAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Restores an archived skill to active discovery without changing its published revisions.</summary>
    Task<SkillDetail> RestoreAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Deletes only a never-published skill draft and its classifications, retaining an attributed audit snapshot. Published skills must be archived; stale or referenced deletion conflicts.</summary>
    Task DeleteAsync(string slug, long expectedVersion, CancellationToken cancellationToken);

    /// <summary>Changes live classification without changing rubric revisions or published profile requirements.</summary>
    Task<SkillDetail> SetTagsAsync(
        string slug,
        SetSkillTags request,
        CancellationToken cancellationToken
    );

    /// <summary>Returns a stable page of attributable change summaries; snapshots are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained skill snapshot after the same framework-view admission as <see cref="HistoryAsync"/>; an entry of another subject is not found.</summary>
    Task<GrowthHistoryEntry> HistoryEntryAsync(
        string slug,
        Guid entryId,
        CancellationToken cancellationToken
    );
}

/// <summary>Manages organization-owned tag vocabulary. Classification grants no assessment authority.</summary>
/// <remarks>Reads require framework view or maintenance permission; writes require maintenance permission and atomically retain audit. Duplicate names within a group are rejected irrespective of case.</remarks>
public interface ISkillTags
{
    /// <summary>Lists tags in group/name order within the admitted organization.</summary>
    Task<IReadOnlyList<SkillTag>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Creates a named tag with an optional dimension group.</summary>
    Task<SkillTag> CreateAsync(CreateSkillTag request, CancellationToken cancellationToken);

    /// <summary>Renames or regroups a tag, rejecting stale versions and duplicates.</summary>
    Task<SkillTag> SaveAsync(Guid id, SaveSkillTag request, CancellationToken cancellationToken);

    /// <summary>Deletes a current tag and its skill classifications, rejecting stale versions. Affected skills receive new versions and audit snapshots; published requirements and retained history are unchanged.</summary>
    Task DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken);
}

/// <summary>Maintains named target profiles with explicit references to published skill revisions and levels.</summary>
/// <remarks>Reads require framework view or maintenance permission; writes require maintenance permission. Each operation owns its business/audit transaction. Missing or unpublished requirements are invalid, and stale writes conflict.</remarks>
public interface ITargetProfiles
{
    /// <summary>Lists a stable authorized page of target profiles.</summary>
    Task<PagedResult<TargetProfileSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken,
        string? state = null,
        string? sort = null,
        bool descending = false
    );

    /// <summary>Creates an empty profile draft.</summary>
    Task<TargetProfileDetail> CreateAsync(CancellationToken cancellationToken);

    /// <summary>Returns the current draft and published profile with historical revision numbers.</summary>
    Task<TargetProfileDetail> GetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Loads an exact profile revision, retaining its original skill requirements.</summary>
    Task<TargetProfileRevision> GetRevisionAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    );

    /// <summary>Saves incomplete profile text and valid published skill references without publishing them.</summary>
    Task<TargetProfileDetail> SaveDraftAsync(
        string slug,
        SaveTargetProfileDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Validates and publishes the current explicit requirements.</summary>
    Task<TargetProfileDetail> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Starts a draft copied from the latest publication without refreshing its skill references.</summary>
    Task<TargetProfileDetail> ReviseAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Returns a stable page of attributable profile change summaries; requirements are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained profile snapshot and its exact requirements after the same framework-view admission as <see cref="HistoryAsync"/>; an entry of another subject is not found.</summary>
    Task<GrowthHistoryEntry> HistoryEntryAsync(
        string slug,
        Guid entryId,
        CancellationToken cancellationToken
    );
}

public sealed class GrowthNotFoundException : Exception;

public sealed class GrowthConflictException : Exception;

public sealed class GrowthValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
