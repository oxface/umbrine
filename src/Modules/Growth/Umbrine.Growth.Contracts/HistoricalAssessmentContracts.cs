using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public sealed record HistoricalParticipant(string Key, string Name, string Role);

public sealed record HistoricalSkillContribution(
    string ParticipantKey,
    string? AssessedLevel,
    string Narrative
);

public sealed record HistoricalExperienceClaim(
    string Key,
    decimal? Xp,
    string Scope,
    string Evidence,
    string SourceLocation
);

public sealed record HistoricalSkillResult(
    string Key,
    string SourceLocation,
    string Category,
    string SkillName,
    string RequiredLevel,
    string? AssessedLevel,
    string RubricReference,
    string Narrative,
    string PreviousFindings,
    string NewEvidence,
    string RemainingGaps,
    IReadOnlyList<string> LevelOrder,
    IReadOnlyList<HistoricalSkillContribution> Contributions,
    IReadOnlyList<HistoricalExperienceClaim> Experience
);

public sealed record HistoricalConclusion(
    string Key,
    string? ParticipantKey,
    string Section,
    string Text,
    string SourceLocation
);

public sealed record HistoricalReportedSummary(
    string Category,
    int Exceeds,
    int Meets,
    int Below,
    int Unassessed
);

public sealed record HistoricalAssessmentContent(
    string Title,
    DateOnly? AsOf,
    string PersonName,
    string CurrentPosition,
    string TargetPosition,
    string Context,
    string SourceName,
    string SourceReference,
    string SourceSha256,
    string SourceText,
    string Notes,
    IReadOnlyList<HistoricalParticipant> Participants,
    IReadOnlyList<HistoricalSkillResult> Skills,
    IReadOnlyList<HistoricalConclusion> Conclusions,
    IReadOnlyList<HistoricalReportedSummary> ReportedSummaries
);

[JsonConverter(typeof(JsonStringEnumConverter<HistoricalAssessmentState>))]
public enum HistoricalAssessmentState
{
    [JsonStringEnumMemberName("draft")]
    Draft = 1,

    [JsonStringEnumMemberName("recorded")]
    Recorded = 2,
}

[JsonConverter(typeof(JsonStringEnumConverter<HistoricalGradeComparison>))]
public enum HistoricalGradeComparison
{
    [JsonStringEnumMemberName("exceeds")]
    Exceeds = 1,

    [JsonStringEnumMemberName("meets")]
    Meets = 2,

    [JsonStringEnumMemberName("below")]
    Below = 3,

    [JsonStringEnumMemberName("unassessed")]
    Unassessed = 4,

    [JsonStringEnumMemberName("unknown")]
    Unknown = 5,
}

public sealed record HistoricalSkillComparison(
    string SkillKey,
    HistoricalGradeComparison Comparison
);

public sealed record HistoricalAssessmentSummary(
    string Slug,
    long Version,
    string Title,
    DateOnly? AsOf,
    HistoricalAssessmentState State,
    string SourceSha256
);

public sealed record HistoricalAssessmentDetail(
    string Slug,
    long Version,
    HistoricalAssessmentState State,
    DateTimeOffset? RecordedAt,
    HistoricalAssessmentContent Content,
    IReadOnlyList<HistoricalSkillComparison> Comparisons
);

/// <summary>One attributable transcription change, without its retained record or reason.</summary>
public sealed record HistoricalAssessmentHistorySummary(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action
);

/// <summary>One attributable transcription change with its full retained record and correction reason.</summary>
public sealed record HistoricalAssessmentHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    HistoricalAssessmentDetail Record,
    string? Reason
);

public sealed record SaveHistoricalAssessment(
    HistoricalAssessmentContent Content,
    long ExpectedVersion
);

public sealed record CorrectHistoricalAssessment(string Reason, long ExpectedVersion);

/// <summary>Retains external assessment sources for the currently linked Personnel person's development planning.</summary>
/// <remarks>Every operation requires own-roadmap authority, active organization admission and the current trusted person/account link. These private source records never confirm current rubric coverage, create native review approvals, alter Personnel ratings or sum experience claims. Writes own their transaction and audit, reject stale versions, and preserve unknown original criteria and source attribution. Recorded transcriptions are frozen until explicitly reopened for correction.</remarks>
public interface IMyAssessmentHistory
{
    /// <summary>Lists only the currently linked person’s retained sources in stable date order.</summary>
    Task<PagedResult<HistoricalAssessmentSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Creates an incomplete private source draft without inventing historical review participants or criteria.</summary>
    Task<HistoricalAssessmentDetail> CreateAsync(CancellationToken cancellationToken);

    /// <summary>Returns an owned source record, including original labels, limitations and independent grade comparisons.</summary>
    Task<HistoricalAssessmentDetail> GetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Saves draft source wording and structured claims verbatim, rejecting stale versions and duplicate source hashes.</summary>
    Task<HistoricalAssessmentDetail> SaveAsync(
        string slug,
        SaveHistoricalAssessment request,
        CancellationToken cancellationToken
    );

    /// <summary>Freezes a complete transcription without confirming its claims or current proficiency.</summary>
    Task<HistoricalAssessmentDetail> RecordAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Opens a recorded transcription for correction with an explicit retained reason; earlier snapshots remain intact.</summary>
    Task<HistoricalAssessmentDetail> CorrectAsync(
        string slug,
        CorrectHistoricalAssessment request,
        CancellationToken cancellationToken
    );

    /// <summary>Pages attributable change summaries for the current person’s source record; transcription snapshots are read one entry at a time.</summary>
    Task<PagedResult<HistoricalAssessmentHistorySummary>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one full transcription snapshot and its correction reason after the same own-source admission as <see cref="HistoryAsync"/>; an entry of another record is not found.</summary>
    Task<HistoricalAssessmentHistoryEntry> HistoryEntryAsync(
        string slug,
        Guid entryId,
        CancellationToken cancellationToken
    );
}
