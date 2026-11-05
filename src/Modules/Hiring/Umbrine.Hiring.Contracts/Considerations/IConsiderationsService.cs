using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Contracts.Considerations;

public static class ConsiderationPermissions
{
    public const string View = "hiring.considerations.view";
    public const string Maintain = "hiring.considerations.maintain";
    public const string ViewAll = "hiring.considerations.view-all";
}

public sealed record CandidateContext(string CvText, string ScreeningNotes);

public sealed record CreateConsideration(string CandidateSlug, string OpeningSlug);

public sealed record SaveCandidateContext(CandidateContext Context, long ExpectedVersion);

public sealed record ConsiderationSummary(
    string Slug,
    string CandidateName,
    string CandidateSlug,
    string OpeningName,
    string OpeningSlug,
    bool IsArchived
);

public sealed record ConsiderationDetail(
    string Slug,
    long Version,
    CandidateSummary Candidate,
    OpeningSummary Opening,
    CandidateContext Context,
    bool IsArchived
);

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
    Task<ConsiderationDetail> CreateAsync(
        CreateConsideration request,
        CancellationToken cancellationToken
    );
    Task<ConsiderationDetail> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    );
    Task<ConsiderationDetail> SaveContextAsync(
        string considerationSlug,
        SaveCandidateContext request,
        CancellationToken cancellationToken
    );
    Task<ConsiderationDetail> SetArchivedAsync(
        string considerationSlug,
        ArchiveHiringRecord request,
        CancellationToken cancellationToken
    );
    Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string considerationSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class ConsiderationNotFoundException : Exception;
