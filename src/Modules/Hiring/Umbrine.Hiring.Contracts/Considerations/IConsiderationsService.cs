using System.Text.Json.Serialization;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations.Screening;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Contracts.Considerations;

public static class ConsiderationPermissions
{
    public const string View = "hiring.considerations.view";
    public const string Maintain = "hiring.considerations.maintain";
    public const string Decide = "hiring.considerations.decide";
    public const string ViewAll = "hiring.considerations.view-all";
}

public sealed record CandidateContext(string CvText, string ScreeningNotes)
{
    [JsonRequired]
    public string BackgroundNotes { get; init; } = "";
}

public sealed record SelectCandidateBackground(
    bool Include,
    long ExpectedVersion,
    long ExpectedCandidateVersion
);

public sealed record CreateConsideration(string CandidateSlug, string OpeningSlug)
{
    public bool IncludeBackgroundNotes { get; init; }
}

public sealed record RegisterCandidateForOpening(
    string OpeningSlug,
    CandidateProfile Profile,
    CandidateSources Sources,
    bool IncludeBackgroundNotes
);

public sealed record RefreshCandidateCv(long ExpectedVersion, long ExpectedCandidateVersion);

public sealed record SaveScreeningNotes(string ScreeningNotes, long ExpectedVersion);

public sealed record ConsiderationSummary(
    string Slug,
    string CandidateName,
    string CandidateSlug,
    string OpeningName,
    string OpeningSlug,
    bool IsArchived
)
{
    public ScreeningOutcome? ScreeningOutcome { get; init; }
    public string? WorkflowStage { get; init; }
    public string? WorkflowState { get; init; }
}

public sealed record ConsiderationDetail(
    string Slug,
    long Version,
    CandidateSummary Candidate,
    OpeningSummary Opening,
    CandidateContext Context,
    bool IsArchived
)
{
    public ScreeningOutcome? ScreeningOutcome { get; init; }

    [JsonRequired]
    public bool UsesCandidateBackgroundNotes { get; init; }

    [JsonRequired]
    public bool HasDifferentCandidateCv { get; init; }

    [JsonRequired]
    public long CandidateVersion { get; init; }
}

/// <summary>Owns private candidate context for one Opening, without granting access to other considerations for the same candidate.</summary>
/// <remarks>Viewing requires candidate/Opening viewing and consideration viewing or maintenance. Without the explicit view-all permission only the creator's records are accessible. Maintenance never implies view-all. Writes are versioned and audited; archive is separate from candidate progression.</remarks>
public interface IConsiderationsService
{
    Task<PagedResult<ConsiderationSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? candidateSlug,
        string? openingSlug,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    );

    /// <summary>Atomically creates a reviewed candidate identity and its first Opening case. Requires both maintenance permissions; matching is advisory.</summary>
    Task<ConsiderationDetail> RegisterCandidateAsync(
        RegisterCandidateForOpening request,
        CancellationToken cancellationToken
    );

    /// <summary>Explicitly replaces only this case's CV snapshot with the current profile CV, retaining its screening and previous audit snapshots.</summary>
    Task<ConsiderationDetail> RefreshCvAsync(
        string considerationSlug,
        RefreshCandidateCv request,
        CancellationToken cancellationToken
    );

    /// <summary>Selects or removes a separate candidate-background source snapshot. Requires case maintenance and candidate viewing; screening is never changed. Include refreshes the current snapshot with both expected versions checked.</summary>
    Task<ConsiderationDetail> SelectBackgroundAsync(
        string considerationSlug,
        SelectCandidateBackground request,
        CancellationToken cancellationToken
    );
    Task<ConsiderationDetail> CreateAsync(
        CreateConsideration request,
        CancellationToken cancellationToken
    );
    Task<ConsiderationDetail> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    );
    Task<ConsiderationDetail> SaveScreeningNotesAsync(
        string considerationSlug,
        SaveScreeningNotes request,
        CancellationToken cancellationToken
    );
    Task<ConsiderationDetail> SetArchivedAsync(
        string considerationSlug,
        ArchiveHiringRecord request,
        CancellationToken cancellationToken
    );

    /// <summary>Pages the case's attributable history, newest first.</summary>
    /// <remarks>Requires case visibility plus criterion and Opening-type viewing. Interview-preparation events
    /// keep their event, actor and time for every case viewer, but carry details only when the caller can
    /// currently view both the interviewer registry and interview content, like the live preparation read.</remarks>
    Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string considerationSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class ConsiderationNotFoundException : Exception;
