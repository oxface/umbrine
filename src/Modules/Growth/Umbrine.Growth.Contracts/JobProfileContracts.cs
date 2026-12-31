using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public sealed record JobProfileReference(string Slug, int Revision, string Name);

/// <summary>An exact published profile revision; <see cref="Requirements"/> resolves the content's pinned requirements in order.</summary>
public sealed record PublishedJobProfile(
    JobProfileReference Reference,
    TargetProfileDraft Content,
    IReadOnlyList<ProfileRequirementDetail> Requirements
);

/// <summary>Provides published organization skill requirements to admitted module consumers.</summary>
/// <remarks>Definitions remain Growth-owned. Consumers enforce their own person and operation authority; no private person data or unpublished definitions are returned.</remarks>
public interface IJobProfileDirectory
{
    /// <summary>Lists published profile revisions using their published names.</summary>
    Task<PagedResult<JobProfileReference>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Reads an exact published profile revision; unavailable references are rejected.</summary>
    Task<PublishedJobProfile> GetAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    );
}
