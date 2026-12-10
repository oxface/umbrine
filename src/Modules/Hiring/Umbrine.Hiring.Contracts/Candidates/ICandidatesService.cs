using System.Text.Json;
using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Hiring.Contracts.Candidates;

public static class CandidatePermissions
{
    public const string View = "hiring.candidates.view";
    public const string Maintain = "hiring.candidates.maintain";
}

public sealed record CandidateProfile(string Name, string Email, string ExternalReference)
{
    [JsonRequired]
    public string ExternalSystem { get; init; } = "";
}

public sealed record CandidateSources(string CvText, string BackgroundNotes);

public sealed record SaveCandidateSources(CandidateSources Sources, long ExpectedVersion);

public sealed record CandidateMatch(
    CandidateSummary Candidate,
    bool EmailMatches,
    bool ExternalIdentityMatches
);

public sealed record CandidateSummary(string Slug, string Name, string Email, bool IsArchived);

public sealed record CandidateDetail(
    string Slug,
    long Version,
    CandidateProfile Profile,
    bool IsArchived
)
{
    [JsonRequired]
    public CandidateSources Sources { get; init; } = new("", "");
}

public sealed record SaveCandidate(CandidateProfile Profile, long ExpectedVersion);

public sealed record ArchiveHiringRecord(bool IsArchived, long ExpectedVersion);

/// <summary>One attributable event in a candidate, case or interview history.</summary>
/// <param name="Details">The event snapshot, or <see langword="null"/> when the caller may see that the event
/// happened but lacks the separate permissions that guard its recorded content.</param>
public sealed record CandidateHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement? Details
);

/// <summary>Owns shared organization candidate identity, independent of application accounts and private Opening considerations.</summary>
/// <remarks>Requires candidate viewing/maintenance. Mutations commit business and audit state together; archiving retains considerations and history. Duplicate matching is explicit human work.</remarks>
public interface ICandidatesService
{
    Task<PagedResult<CandidateSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    );

    /// <summary>Suggests same-organization identity matches, including archived profiles. Never merges or exposes consideration data.</summary>
    Task<IReadOnlyList<CandidateMatch>> FindMatchesAsync(
        string? email,
        string? externalSystem,
        string? externalReference,
        CancellationToken cancellationToken
    );

    /// <summary>Saves shared source material without changing the snapshots already used in Openings.</summary>
    Task<CandidateDetail> SaveSourcesAsync(
        string candidateSlug,
        SaveCandidateSources request,
        CancellationToken cancellationToken
    );
    Task<CandidateDetail> CreateAsync(CancellationToken cancellationToken);
    Task<CandidateDetail> GetAsync(string candidateSlug, CancellationToken cancellationToken);
    Task<CandidateDetail> SaveAsync(
        string candidateSlug,
        SaveCandidate request,
        CancellationToken cancellationToken
    );
    Task<CandidateDetail> SetArchivedAsync(
        string candidateSlug,
        ArchiveHiringRecord request,
        CancellationToken cancellationToken
    );
    Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string candidateSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class CandidateNotFoundException : Exception;
