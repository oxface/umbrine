using System.Text.Json.Serialization;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Workflows;

namespace Umbrine.Hiring.Contracts.Interviews;

public sealed record StartInterviewSession(
    long ExpectedPreparationVersion,
    string ExpectedSourceVersion,
    string SharedContext,
    int ActivityKey = 0
);

public sealed record ShareInterviewSession(Guid PersonId, bool IsShared, long ExpectedVersion);

public sealed record InterviewSessionSummary(
    string Slug,
    string CandidateName,
    string OpeningName,
    string Name,
    DateTimeOffset StartedAt,
    int ActivityKey = 0
);

public sealed record InterviewParticipant(
    Guid PersonId,
    string DisplayName,
    bool IsShared,
    bool CanShare
);

/// <summary>A criterion's retained rubric and Opening expectation in an interview session.
/// <see cref="TargetLevelKey"/> is an exact level key of the retained rubric, or null when there is no comparable target.</summary>
public sealed record InterviewCriterion(
    string Slug,
    int Revision,
    CriterionDraft Content,
    string? TargetLevelKey,
    string AssessmentNotes
)
{
    /// <summary>An Opening target that is not a level of the retained rubric, kept for review and never compared.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? UnresolvedTargetLevelKey { get; init; }
}

public sealed record InterviewMaterial(
    string Slug,
    int Revision,
    Guid PersonId,
    bool IsBackup,
    string Rationale,
    InterviewContentDraft Content
)
{
    public string DiscussionGuide { get; init; } = "";
    public int? PlannedMinutes { get; init; }
}

public sealed record InterviewSessionSection(
    string Key,
    string Title,
    string Objective,
    string Responsibility,
    int? Minutes,
    string DeliveryNotes,
    IReadOnlyList<string> CriterionSlugs,
    IReadOnlyList<Guid> ParticipantIds,
    IReadOnlyList<InterviewMaterial> Materials
);

public sealed record InterviewSessionDetail(
    string Slug,
    long Version,
    string CandidateName,
    string OpeningName,
    string Name,
    int? TotalMinutes,
    DateTimeOffset StartedAt,
    string SharedContext,
    InterviewTiming Timing,
    string? ConsiderationSlug,
    bool CanManage,
    long PreparationVersion,
    IReadOnlyList<InterviewParticipant> Participants,
    IReadOnlyList<InterviewCriterion> Criteria,
    IReadOnlyList<InterviewSessionSection> Sections
)
{
    public string OpeningDescription { get; init; } = "";
    public int ActivityKey { get; init; }
    public IReadOnlyList<HiringStageHandoff> StageHandoffs { get; init; } = [];
}

/// <summary>One private evidence entry, optionally attached to a section, criterion or selected material.</summary>
public sealed record InterviewEvidence(
    Guid Id,
    string? SectionKey,
    string? CriterionSlug,
    string? MaterialSlug,
    string Text
);

public sealed record InterviewNotes(
    long Version,
    string GeneralNotes,
    IReadOnlyList<InterviewEvidence> Evidence
);

public sealed record SaveInterviewNotes(
    long ExpectedVersion,
    string GeneralNotes,
    IReadOnlyList<InterviewEvidence> Evidence
);

/// <summary>Owns explicitly shared interview workspaces and independent private evidence capture.</summary>
/// <remarks>Creation requires maintenance of a visible candidate case and current saved preparation.
/// Sessions retain the prepared sections, rubric snapshots and immutable published material used at creation.
/// Only the creator or explicitly shared, currently linked active organization members can read a session.
/// Sharing grants no candidate-case or library permissions. Only the creator with case maintenance can change sharing.
/// Notes and their history are always scoped to the current human; organizers and view-all grants do not bypass this.
/// Mutations atomically persist optimistic version checks and audit. Revocation/link changes remove participant access.</remarks>
public interface IInterviewSessions
{
    Task<InterviewSessionDetail> StartAsync(
        string considerationSlug,
        StartInterviewSession request,
        CancellationToken cancellationToken
    );
    Task<PagedResult<InterviewSessionSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? considerationSlug,
        CancellationToken cancellationToken
    );
    Task<InterviewSessionDetail> GetAsync(string slug, CancellationToken cancellationToken);
    Task<InterviewSessionDetail> ShareAsync(
        string slug,
        ShareInterviewSession request,
        CancellationToken cancellationToken
    );
    Task<InterviewNotes> GetNotesAsync(string slug, CancellationToken cancellationToken);
    Task<InterviewNotes> SaveNotesAsync(
        string slug,
        SaveInterviewNotes request,
        CancellationToken cancellationToken
    );
    Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );
    Task<PagedResult<CandidateHistoryEntry>> GetNotesHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class InterviewSessionNotFoundException : Exception;
