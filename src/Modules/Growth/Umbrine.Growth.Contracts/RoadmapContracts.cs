using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public sealed record RoadmapProfileReference(string Slug, int Revision);

/// <summary>A provisional or approved starting level for one skill.</summary>
/// <remarks>When <paramref name="SourceReviewId" /> is set, the entry is a server-made copy of approved standing:
/// <paramref name="Source" /> and <paramref name="Notes" /> are server-owned and saves reject any change to them.
/// Otherwise both are owner-written, self-reported text.</remarks>
public sealed record RoadmapBaseline(
    string SkillSlug,
    int Revision,
    string LevelKey,
    DateOnly AssessedOn,
    string Source,
    string Notes,
    Guid? SourceReviewId = null
);

public sealed record RoadmapPlan(
    RoadmapProfileReference? TargetProfile,
    DateOnly? StartsOn,
    DateOnly? EndsOn,
    DateOnly? NextReviewOn,
    string Notes,
    IReadOnlyList<RoadmapBaseline> Baselines
);

public sealed record SaveRoadmapPlan(RoadmapPlan Content, long ExpectedVersion, string Title = "");

[JsonConverter(typeof(JsonStringEnumConverter<RoadmapState>))]
public enum RoadmapState
{
    [JsonStringEnumMemberName("active")]
    Active = 1,

    [JsonStringEnumMemberName("closed")]
    Closed = 2,
}

public sealed record RoadmapDetail(
    Guid Id,
    long Version,
    RoadmapPlan Content,
    string Title,
    RoadmapState State,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ClosedAt
);

public sealed record RoadmapSummary(
    Guid Id,
    string Title,
    RoadmapState State,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ClosedAt
);

public sealed record MyRoadmapWorkspace(
    string PersonSlug,
    string DisplayName,
    RoadmapDetail? Roadmap
);

public sealed record RoadmapDefinitionOption(string Slug, string Name, int Revision);

public sealed record ObjectiveRequirement(
    string SkillSlug,
    int Revision,
    string LevelKey,
    string? PointKey
);

public sealed record RoadmapEvidence(string Label, string? Url, string SuppliedText);

public sealed record RoadmapProgressEntry(
    string Key,
    DateOnly RecordedOn,
    string Notes,
    IReadOnlyList<RoadmapEvidence> Evidence
);

public sealed record RoadmapObjectiveDraft(
    string Title,
    string Activities,
    string EvidenceExpectations,
    DateOnly? DueOn,
    IReadOnlyList<ObjectiveRequirement> Requirements,
    IReadOnlyList<RoadmapProgressEntry> Progress
);

[JsonConverter(typeof(JsonStringEnumConverter<RoadmapObjectiveState>))]
public enum RoadmapObjectiveState
{
    [JsonStringEnumMemberName("planned")]
    Planned = 1,

    [JsonStringEnumMemberName("in-progress")]
    InProgress = 2,

    [JsonStringEnumMemberName("self-completed")]
    SelfCompleted = 3,

    [JsonStringEnumMemberName("cancelled")]
    Cancelled = 4,

    [JsonStringEnumMemberName("accepted")]
    Accepted = 5,
}

public sealed record RoadmapObjectiveDetail(
    string Slug,
    long Version,
    RoadmapObjectiveState State,
    RoadmapObjectiveDraft Content,
    DateTimeOffset? CompletedAt,
    string CompletionDescription,
    string CancellationReason,
    Guid RoadmapId,
    Guid? PendingCancellationId = null
);

public sealed record RoadmapObjectiveSummary(
    string Slug,
    long Version,
    string Title,
    RoadmapObjectiveState State,
    DateOnly? DueOn,
    ObjectiveReviewStatus AssessmentStatus = ObjectiveReviewStatus.Draft
);

public sealed record SaveRoadmapObjective(RoadmapObjectiveDraft Content, long ExpectedVersion);

public sealed record CompleteRoadmapObjective(string Description, long ExpectedVersion);

public sealed record CancelRoadmapObjective(string Reason, long ExpectedVersion);

/// <summary>Self-owned planning for the currently linked Personnel person in the admitted organization.</summary>
/// <remarks>Every operation requires the own-roadmap permission, active admission and a current trusted person/account link. No caller-supplied person identity grants access. Writes atomically retain audit, reject stale versions, and never confirm proficiency or human acceptance.</remarks>
public interface IMyRoadmap
{
    /// <summary>Reads the current linked person's workspace without creating data.</summary>
    Task<MyRoadmapWorkspace> GetAsync(CancellationToken cancellationToken);

    /// <summary>Reads a particular owned roadmap, including closed plans, without changing the active selection.</summary>
    Task<MyRoadmapWorkspace> GetRoadmapAsync(Guid roadmapId, CancellationToken cancellationToken);

    /// <summary>Lists the linked person's active and closed roadmaps, newest first.</summary>
    Task<PagedResult<RoadmapSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Creates an active roadmap seeded from current approved levels for the linked person; another active roadmap conflicts.</summary>
    Task<RoadmapDetail> CreateAsync(CancellationToken cancellationToken);

    /// <summary>Closes an owned active roadmap without moving objectives or discarding evidence. Pending assessment requests must be resolved first.</summary>
    Task<RoadmapDetail> CloseAsync(
        Guid roadmapId,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Saves planning context and sourced provisional baselines with exact published references.</summary>
    Task<RoadmapDetail> SaveAsync(
        Guid roadmapId,
        SaveRoadmapPlan request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists only the caller's objectives, optionally filtered by linked skill and self-tracking state.</summary>
    Task<PagedResult<RoadmapObjectiveSummary>> ObjectivesAsync(
        Guid? roadmapId,
        PageRequest page,
        string? skillSlug,
        RoadmapObjectiveState? state,
        CancellationToken cancellationToken
    );

    /// <summary>Creates an incomplete personal objective independently of other objectives and roadmap edits.</summary>
    Task<RoadmapObjectiveDetail> CreateObjectiveAsync(
        Guid roadmapId,
        CancellationToken cancellationToken
    );

    /// <summary>Loads one objective within the caller's roadmap.</summary>
    Task<RoadmapObjectiveDetail> GetObjectiveAsync(
        string slug,
        CancellationToken cancellationToken
    );

    /// <summary>Saves unfinished objective work, dated notes and supplied evidence without confirming any requirement.</summary>
    Task<RoadmapObjectiveDetail> SaveObjectiveAsync(
        string slug,
        SaveRoadmapObjective request,
        CancellationToken cancellationToken
    );

    /// <summary>Starts a planned objective.</summary>
    Task<RoadmapObjectiveDetail> StartObjectiveAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Retains a self-reported completion snapshot; it creates no accepted coverage or official rating.</summary>
    Task<RoadmapObjectiveDetail> CompleteObjectiveAsync(
        string slug,
        CompleteRoadmapObjective request,
        CancellationToken cancellationToken
    );

    /// <summary>Reopens self-completed or cancelled work while retaining prior outcomes in immutable audit history.</summary>
    Task<RoadmapObjectiveDetail> ReopenObjectiveAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels unfinished, self-tracked work with a reason and without recording completion.</summary>
    Task<RoadmapObjectiveDetail> CancelObjectiveAsync(
        string slug,
        CancelRoadmapObjective request,
        CancellationToken cancellationToken
    );

    /// <summary>Pages change summaries of the caller's admitted roadmap; planning snapshots are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        Guid? roadmapId,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained planning snapshot of the same admitted roadmap as <see cref="HistoryAsync"/>; an entry of another roadmap is not found.</summary>
    Task<GrowthHistoryEntry> HistoryEntryAsync(
        Guid? roadmapId,
        Guid entryId,
        CancellationToken cancellationToken
    );

    /// <summary>Pages change summaries of an owned objective; notes, evidence and state snapshots are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> ObjectiveHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained snapshot of the same owned objective as <see cref="ObjectiveHistoryAsync"/>; an entry of another objective is not found.</summary>
    Task<GrowthHistoryEntry> ObjectiveHistoryEntryAsync(
        string slug,
        Guid entryId,
        CancellationToken cancellationToken
    );
}

/// <summary>Published framework sources for an authorized, linked roadmap owner, independently of catalogue-maintenance authority.</summary>
/// <remarks>Every operation rechecks own-roadmap admission. Drafts are never exposed. Definition reads retain exact revisions; contextual visibility grants no write or assessment authority.</remarks>
public interface IMyRoadmapFramework
{
    /// <summary>Lists a tenant-scoped skill's published revision numbers for explicit planning references; never exposes draft revisions.</summary>
    Task<IReadOnlyList<int>> SkillRevisionsAsync(string slug, CancellationToken cancellationToken);

    Task<PagedResult<RoadmapDefinitionOption>> SkillsAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );
    Task<PagedResult<RoadmapDefinitionOption>> ProfilesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );
    Task<SkillRevision> SkillAsync(string slug, int revision, CancellationToken cancellationToken);
    Task<TargetProfileRevision> ProfileAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    );
}
