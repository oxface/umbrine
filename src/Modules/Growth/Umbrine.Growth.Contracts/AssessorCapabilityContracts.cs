using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<AssessorCapabilityKind>))]
public enum AssessorCapabilityKind
{
    Skill = 1,
    Tag = 2,
}

public sealed record AssessorCapability(Guid Id, string Name, string Group);

public sealed record MyAssessorCapabilities(
    long Version,
    IReadOnlyList<AssessorCapability> Skills,
    IReadOnlyList<AssessorCapability> TaggedAreas,
    IReadOnlyList<AssessorEvidenceChoice> Evidence
);

public sealed record SaveAssessorCapabilities(
    long ExpectedVersion,
    IReadOnlyList<Guid> SkillIds,
    IReadOnlyList<Guid> TagIds,
    IReadOnlyList<AssessorEvidenceReference>? Evidence = null
);

public sealed record ReviewCapabilitySkill(string SkillSlug, string Name);

public sealed record ReviewAssessorMatch(
    ReviewPerson Person,
    IReadOnlyList<string> SkillSlugs,
    IReadOnlyList<AssessorEvidenceSummary> Evidence
);

public sealed record ReviewAssessorCoverage(
    IReadOnlyList<ReviewCapabilitySkill> Skills,
    IReadOnlyList<ReviewAssessorMatch> Matches
);

/// <summary>Owns the currently linked person's advisory Growth assessment declarations.</summary>
public interface IMyAssessorCapabilities
{
    /// <summary>Reads the person's current declarations and optimistic version.</summary>
    Task<MyAssessorCapabilities> GetAsync(CancellationToken cancellationToken);

    /// <summary>Lists active framework skills or tags that can be declared.</summary>
    Task<PagedResult<AssessorCapability>> OptionsAsync(
        AssessorCapabilityKind kind,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Lists finalized records that the person can explicitly reference from their declarations.</summary>
    Task<PagedResult<AssessorEvidenceChoice>> EvidenceOptionsAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Replaces the person's declarations without changing any assessment permissions.</summary>
    Task<MyAssessorCapabilities> SaveAsync(
        SaveAssessorCapabilities request,
        CancellationToken cancellationToken
    );
}
