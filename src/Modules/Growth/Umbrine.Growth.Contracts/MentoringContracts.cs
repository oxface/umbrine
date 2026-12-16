using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<RoadmapParticipantKind>))]
public enum RoadmapParticipantKind
{
    [JsonStringEnumMemberName("mentor")]
    Mentor = 1,

    [JsonStringEnumMemberName("reader")]
    Reader = 2,
}

public sealed record RoadmapParticipant(
    Guid UserId,
    Guid PersonId,
    string DisplayName,
    RoadmapParticipantKind Kind,
    bool IsAvailable
);

public sealed record RoadmapParticipantSet(
    string PersonSlug,
    string DisplayName,
    long Version,
    IReadOnlyList<RoadmapParticipant> Participants
);

public sealed record MentoringSummary(
    string PersonSlug,
    string DisplayName,
    int MentorCount,
    int ReaderCount,
    int UnavailableCount,
    bool HasRoadmap
);

public sealed record MentoringCandidate(Guid UserId, Guid PersonId, string DisplayName);

public sealed record ChangeRoadmapParticipant(
    Guid UserId,
    RoadmapParticipantKind Kind,
    bool IsAssigned,
    long ExpectedVersion
);

public sealed record SharedRoadmapSummary(
    string PersonSlug,
    string DisplayName,
    IReadOnlyList<RoadmapParticipantKind> Kinds,
    bool IsAssessor,
    bool HasRoadmap
);

public sealed record SharedRoadmapWorkspace(
    string PersonSlug,
    string DisplayName,
    RoadmapDetail? Roadmap,
    IReadOnlyList<RoadmapParticipant> Participants
);

/// <summary>Coordinates explicit mentor/reader assignments without granting access to roadmap content.</summary>
/// <remarks>Every operation requires live organization admission and mentoring-coordination permission.
/// Changes revalidate participant membership/links, reject stale participant-set versions and atomically
/// retain audit. The participant set can precede the roadmap and has an independent version.</remarks>
public interface IMentoringAssignments
{
    /// <summary>Lists only coordination metadata for applied people, including those without accounts or roadmaps.</summary>
    Task<PagedResult<MentoringSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Returns current assignments and their live membership/link availability; an absent set has version zero.</summary>
    Task<RoadmapParticipantSet> GetAsync(string personSlug, CancellationToken cancellationToken);

    /// <summary>Finds active linked participants other than the employee; eligibility is rechecked on assignment.</summary>
    Task<PagedResult<MentoringCandidate>> CandidatesAsync(
        string personSlug,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Adds or removes one explicit relationship at the observed version, without editing a roadmap or granting permission.</summary>
    Task<RoadmapParticipantSet> ChangeAsync(
        string personSlug,
        ChangeRoadmapParticipant request,
        CancellationToken cancellationToken
    );

    /// <summary>Pages assignment change summaries without exposing roadmap history; snapshots are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained assignment snapshot after the same coordinator admission as <see cref="HistoryAsync"/>; an entry of another person is not found.</summary>
    Task<GrowthHistoryEntry> HistoryEntryAsync(
        string personSlug,
        Guid entryId,
        CancellationToken cancellationToken
    );
}

/// <summary>Exposes the current employee's participants without assignment-management authority.</summary>
public interface IMyRoadmapParticipants
{
    /// <summary>Resolves the current owner through existing own-roadmap admission, even before roadmap creation.</summary>
    Task<RoadmapParticipantSet> GetAsync(CancellationToken cancellationToken);
}

/// <summary>Reads saved roadmaps through person-wide mentor/reader relationships or particular roadmap assessor assignments.</summary>
/// <remarks>Every operation checks current membership, participant account/person link and assignment.
/// Lists filter before counting/paging. These reads expose neither private assistant conversations nor
/// unrelated HR/review records; referenced definitions must occur in the permitted record or its history.</remarks>
public interface ISharedRoadmaps
{
    Task<PagedResult<SharedRoadmapSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Reads the active (or latest admitted) workspace; the person-wide mentor/reader roster is included only for a current mentor/reader, never for a plan-only assessor.</summary>
    Task<SharedRoadmapWorkspace> GetAsync(string personSlug, CancellationToken cancellationToken);

    /// <summary>Lists only the active and closed roadmaps admitted through the current relationships and capabilities.</summary>
    Task<PagedResult<RoadmapSummary>> RoadmapsAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Reads one assigned person's retained roadmap; another person's ID grants no access. The roster follows the same rule as <see cref="GetAsync"/>.</summary>
    Task<SharedRoadmapWorkspace> GetRoadmapAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    );

    Task<PagedResult<RoadmapObjectiveSummary>> ObjectivesAsync(
        string personSlug,
        Guid? roadmapId,
        PageRequest page,
        string? skillSlug,
        RoadmapObjectiveState? state,
        CancellationToken cancellationToken
    );

    Task<RoadmapObjectiveDetail> GetObjectiveAsync(
        string personSlug,
        string objectiveSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Pages change summaries of an admitted roadmap; snapshots are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string personSlug,
        Guid? roadmapId,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained snapshot of the same admitted roadmap as <see cref="HistoryAsync"/>; an entry of another roadmap is not found.</summary>
    Task<GrowthHistoryEntry> HistoryEntryAsync(
        string personSlug,
        Guid? roadmapId,
        Guid entryId,
        CancellationToken cancellationToken
    );

    /// <summary>Pages change summaries of an admitted objective; snapshots are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> ObjectiveHistoryAsync(
        string personSlug,
        string objectiveSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained snapshot of the same admitted objective as <see cref="ObjectiveHistoryAsync"/>; an entry of another objective is not found.</summary>
    Task<GrowthHistoryEntry> ObjectiveHistoryEntryAsync(
        string personSlug,
        string objectiveSlug,
        Guid entryId,
        CancellationToken cancellationToken
    );

    Task<SkillRevision> SkillAsync(
        string personSlug,
        string skillSlug,
        int revision,
        CancellationToken cancellationToken
    );

    Task<TargetProfileRevision> ProfileAsync(
        string personSlug,
        string profileSlug,
        int revision,
        CancellationToken cancellationToken
    );
}
