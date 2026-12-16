using System.Text.Json;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Contracts.Interviewers;

public static class InterviewerPermissions
{
    public const string View = "hiring.interviewers.view";
    public const string Maintain = "hiring.interviewers.maintain";
}

public sealed record InterviewerQualification(
    string CriterionSlug,
    int Revision,
    string MaximumLevelKey,
    string RubricFingerprint
)
{
    /// <summary>Optional technologies and specialisms for this criterion, used as human/assistant context rather than deterministic coverage.</summary>
    public string? TechnologyContext { get; init; }
}

public sealed record InterviewerCriterionExpertise(
    InterviewerQualification Qualification,
    string Name,
    string MaximumLevelLabel,
    bool NeedsReview
);

public sealed record InterviewerExpertiseDetail(
    Guid PersonId,
    string PersonSlug,
    string DisplayName,
    bool IsAvailable,
    long Version,
    bool IsAcceptingInterviews,
    IReadOnlyList<InterviewerCriterionExpertise> Criteria,
    IReadOnlyList<string> Technologies,
    string Notes
);

public sealed record SaveInterviewerExpertise(
    long ExpectedVersion,
    bool IsAcceptingInterviews,
    IReadOnlyList<InterviewerQualification> Qualifications,
    IReadOnlyList<string> Technologies,
    string Notes
);

public sealed record RegisterInterviewer(Guid PersonId);

public sealed record InterviewerRegistrationCandidate(
    Guid PersonId,
    string PersonSlug,
    string DisplayName
);

public sealed record InterviewerQualificationSource(
    string CriterionSlug,
    CriterionRevision Revision,
    string RubricFingerprint
);

public sealed record OpeningInterviewerMember(
    Guid PersonId,
    string PersonSlug,
    string DisplayName,
    bool IsActive,
    InterviewerExpertiseDetail Expertise
);

public sealed record OpeningCriterionCoverage(
    string CriterionSlug,
    int Revision,
    string Name,
    string? TargetLevel,
    OpeningPriority? Priority,
    IReadOnlyList<Guid> InterviewerIds,
    IReadOnlyList<Guid> ReviewRequiredIds
);

public sealed record OpeningInterviewerPoolDetail(
    long Version,
    IReadOnlyList<OpeningInterviewerMember> Members,
    IReadOnlyList<OpeningCriterionCoverage> Coverage
);

public sealed record SaveOpeningInterviewerPool(
    long ExpectedVersion,
    IReadOnlyList<Guid> PersonIds
);

/// <summary>Selects unregistered Personnel identities to register and add to an Opening pool.</summary>
public sealed record RegisterOpeningInterviewers(
    long ExpectedVersion,
    IReadOnlyList<Guid> PersonIds
);

public sealed record InterviewerCandidate(
    Guid PersonId,
    string PersonSlug,
    string DisplayName,
    int CoveredCriteria,
    int AdditionalCriteria,
    int TotalCriteria,
    int ReviewRequiredCriteria,
    IReadOnlyList<string> Technologies
);

public sealed record InterviewerExpertiseHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    JsonElement Details
);

/// <summary>Maintains the Personnel-backed Hiring registry and Opening-specific selections.</summary>
/// <remarks>Registry view/maintenance are independent of Opening authority. Opening operations also
/// check their source permissions. Registration grants no access. Each mutation commits business
/// state and attributable audit in its own versioned transaction.</remarks>
public interface IInterviewersService
{
    /// <summary>Lists registered interviewers with current Personnel identity and qualification status.</summary>
    Task<PagedResult<InterviewerExpertiseDetail>> ListAsync(
        PageRequest page,
        string? search,
        string? state,
        bool descending,
        CancellationToken cancellationToken
    );

    /// <summary>Lists applied Personnel profiles not already registered; no account is required.</summary>
    Task<PagedResult<InterviewerRegistrationCandidate>> ListRegistrationCandidatesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Registers an available Personnel identity without granting business permissions.</summary>
    Task<InterviewerExpertiseDetail> RegisterAsync(
        RegisterInterviewer request,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the selected pool and coverage against current Opening scope and targets.</summary>
    Task<OpeningInterviewerPoolDetail> GetPoolAsync(
        string openingSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Ranks eligible registry members by additional and total qualified coverage.</summary>
    Task<PagedResult<InterviewerCandidate>> ListCandidatesAsync(
        string openingSlug,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Replaces Opening selection after checking its independent version and registry eligibility.</summary>
    Task<OpeningInterviewerPoolDetail> SavePoolAsync(
        string openingSlug,
        SaveOpeningInterviewerPool request,
        CancellationToken cancellationToken
    );

    /// <summary>Registers the selected people and adds them to the Opening pool as one command.</summary>
    /// <remarks>Requires the authority of registration and pool selection combined: Opening and
    /// registry maintenance plus criterion viewing. The expected pool version is checked before any
    /// write. Registrations, the pool change and their audit entries commit in one transaction or not
    /// at all; a person who is already registered is reused without another registration entry.</remarks>
    Task<OpeningInterviewerPoolDetail> RegisterPoolMembersAsync(
        string openingSlug,
        RegisterOpeningInterviewers request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads one registered profile by its stable Personnel slug.</summary>
    Task<InterviewerExpertiseDetail> GetExpertiseAsync(
        string personSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Updates qualifications/willingness without changing any Opening authoring version.</summary>
    Task<InterviewerExpertiseDetail> SaveExpertiseAsync(
        string personSlug,
        SaveInterviewerExpertise request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads the exact rubric revision and fingerprint for explicit qualification confirmation.</summary>
    Task<InterviewerQualificationSource> GetQualificationSourceAsync(
        string criterionSlug,
        int revision,
        CancellationToken cancellationToken
    );

    /// <summary>Returns attributed profile snapshots, including paused and unavailable interviewers.</summary>
    Task<PagedResult<InterviewerExpertiseHistoryEntry>> GetExpertiseHistoryAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}
