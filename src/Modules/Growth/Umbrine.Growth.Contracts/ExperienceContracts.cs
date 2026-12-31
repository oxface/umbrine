using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public sealed record ExperiencePolicySettings(ExperiencePolicy? Policy);

public sealed record ExperiencePolicy(int Revision, decimal ActiveMonthsPerXp, string Description);

public sealed record ApplyExperiencePolicy(
    int ExpectedRevision,
    decimal ActiveMonthsPerXp,
    string Description
);

public sealed record ExperienceSkill(string SkillSlug, string SkillName, decimal ActiveMonths);

public sealed record ExperienceDraft(
    string Title,
    string Context,
    DateOnly StartsOn,
    DateOnly EndsOn,
    string Frequency,
    string Responsibilities,
    IReadOnlyList<ExperienceSkill> Skills,
    IReadOnlyList<RoadmapEvidence> Evidence
);

public sealed record ExperienceDetail(
    Guid Id,
    long Version,
    bool IsArchived,
    ExperienceDraft Content,
    decimal PeriodMonths
);

public sealed record SaveExperience(long ExpectedVersion, ExperienceDraft Content);

public sealed record ExperienceSnapshot(Guid EntryId, long Version, ExperienceDraft Content);

public sealed record ExperienceTotal(
    string SkillSlug,
    string SkillName,
    decimal ActiveMonths,
    decimal? Xp
);

public sealed record ConfirmedExperience(
    Guid ReviewId,
    string SkillSlug,
    string SkillName,
    DateTimeOffset ConfirmedAt,
    ExperiencePolicy Policy,
    decimal ActiveMonths,
    decimal Xp,
    IReadOnlyList<ExperienceSnapshot> Sources
);

public sealed record ExperienceWorkspace(
    string PersonSlug,
    string DisplayName,
    ExperiencePolicy? Policy,
    IReadOnlyList<ExperienceTotal> Claimed,
    IReadOnlyList<ConfirmedExperience> Confirmed
);

public sealed record ReviewExperienceConfirmation(IReadOnlyList<Guid> SourceIds);

public sealed record ReviewExperienceCalculation(
    string SkillSlug,
    decimal ActiveMonths,
    decimal Xp,
    IReadOnlyList<Guid> SourceIds
);

public sealed record ReviewExperienceSource(
    IReadOnlyList<ExperienceSnapshot> Records,
    decimal? ConfirmedXp = null,
    decimal? ActiveMonthsPerXp = null
);

/// <summary>Owns self-reported practical experience independently of roadmaps and formal proficiency.</summary>
/// <remarks>Own writes require a live person/account link and own-roadmap permission, use observed versions and atomically audit. Shared reads require person-wide mentoring readership; a roadmap-only assessor receives experience only through explicitly included review snapshots. Recording, editing or archiving claims never confirms XP.</remarks>
public interface IPracticalExperience
{
    /// <summary>Returns permitted claimed totals and approved XP with their separate policy/provenance.</summary>
    Task<ExperienceWorkspace> WorkspaceAsync(
        string? personSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Pages current or archived records after owner or person-wide readership admission.</summary>
    Task<PagedResult<ExperienceDetail>> ListAsync(
        string? personSlug,
        PageRequest page,
        string? search,
        bool archived,
        CancellationToken cancellationToken
    );

    /// <summary>Reads one versioned experience record only through its admitted person scope.</summary>
    Task<ExperienceDetail> GetAsync(
        Guid id,
        string? personSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Starts an incomplete record for the linked employee without crediting experience.</summary>
    Task<ExperienceDetail> CreateAsync(CancellationToken cancellationToken);

    /// <summary>Saves the employee’s estimates and evidence, validating dates and canonical skill references.</summary>
    Task<ExperienceDetail> SaveAsync(
        Guid id,
        SaveExperience request,
        CancellationToken cancellationToken
    );

    /// <summary>Excludes a record from current claims while preserving earlier snapshots and approved XP.</summary>
    Task<ExperienceDetail> ArchiveAsync(
        Guid id,
        GrowthVersion request,
        CancellationToken cancellationToken
    );

    /// <summary>Pages attributable change summaries under the same read admission; snapshots are read one entry at a time.</summary>
    Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        Guid id,
        string? personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns one retained record snapshot after the same own or person-wide read admission as <see cref="HistoryAsync"/>; an entry of another record is not found.</summary>
    Task<GrowthHistoryEntry> HistoryEntryAsync(
        Guid id,
        string? personSlug,
        Guid entryId,
        CancellationToken cancellationToken
    );
}

/// <summary>Applies versioned organization XP conversion settings through explicit framework maintenance authority.</summary>
/// <remarks>Direct policy reading requires framework authority; admitted experience/review workspaces include their retained policy. Applied revisions are immutable and never reinterpret existing confirmed results. Stale applies conflict.</remarks>
public interface IExperiencePolicies
{
    /// <summary>Reads the applied conversion for a framework reader, or null before explicit setup.</summary>
    Task<ExperiencePolicy?> GetAsync(CancellationToken cancellationToken);

    /// <summary>Explicitly applies a new immutable conversion revision at the observed organization version.</summary>
    Task<ExperiencePolicy> ApplyAsync(
        ApplyExperiencePolicy request,
        CancellationToken cancellationToken
    );
}
