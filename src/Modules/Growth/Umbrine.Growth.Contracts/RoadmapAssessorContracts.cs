using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public sealed record RoadmapAssessor(ObjectiveReviewActor Actor, bool IsReady);

public sealed record RoadmapAssessorSet(
    Guid RoadmapId,
    long Version,
    RoadmapState State,
    IReadOnlyList<RoadmapAssessor> Assessors
);

/// <summary>Coordination metadata; contains no roadmap title, notes or objective content.</summary>
public sealed record RoadmapAssessorSummary(
    Guid RoadmapId,
    RoadmapState State,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ClosedAt,
    int AssessorCount,
    int PendingReviewCount
);

public sealed record ChangeRoadmapAssessor(Guid UserId, bool IsAssigned, long ExpectedVersion);

/// <summary>Coordinates independent assessors for one roadmap without granting the coordinator content access.</summary>
/// <remarks>Requires live coordination capability. Changes serialize with roadmap closure and objective
/// decisions, retain account/person identities and audit, and reject stale assignment-set versions.
/// Assignments are not inherited by subsequent roadmaps and confer no business permission.</remarks>
public interface IRoadmapAssessors
{
    Task<PagedResult<RoadmapAssessorSummary>> ListAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
    Task<RoadmapAssessorSet> GetAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    );
    Task<RoadmapAssessorSet> ChangeAsync(
        string personSlug,
        Guid roadmapId,
        ChangeRoadmapAssessor request,
        CancellationToken cancellationToken
    );
    Task<PagedResult<GrowthHistoryEntry>> HistoryAsync(
        string personSlug,
        Guid roadmapId,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

/// <summary>Reads assessor identities only after admitting the particular own or shared roadmap.</summary>
public interface IRoadmapAssessorReadership
{
    Task<RoadmapAssessorSet> OwnAsync(Guid roadmapId, CancellationToken cancellationToken);
    Task<RoadmapAssessorSet> SharedAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    );
}
