using System.Text.Json;
using Umbrine.Contracts;

namespace Umbrine.Hiring.Contracts.Candidates;

public static class CandidatePermissions
{
    public const string View = "hiring.candidates.view";
    public const string Maintain = "hiring.candidates.maintain";
}

public sealed record CandidateProfile(string Name, string Email, string ExternalReference);

public sealed record CandidateSummary(string Slug, string Name, string Email, bool IsArchived);

public sealed record CandidateDetail(
    string Slug,
    long Version,
    CandidateProfile Profile,
    bool IsArchived
);

public sealed record SaveCandidate(CandidateProfile Profile, long ExpectedVersion);

public sealed record ArchiveHiringRecord(bool IsArchived, long ExpectedVersion);

public sealed record CandidateHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement Details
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
