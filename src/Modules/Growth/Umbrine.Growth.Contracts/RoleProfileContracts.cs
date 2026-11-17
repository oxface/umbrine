using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public sealed record RoleProfileReference(string Slug, int Revision, string Name);

public sealed record PublishedRoleProfile(
    RoleProfileReference Reference,
    TargetProfileDraft Content
);

/// <summary>Provides published organization skill requirements to admitted module consumers.</summary>
/// <remarks>Definitions remain Growth-owned. Consumers enforce their own person and operation authority; no private person data or unpublished definitions are returned.</remarks>
public interface IRoleProfileDirectory
{
    /// <summary>Lists published profile revisions using their published names.</summary>
    Task<PagedResult<RoleProfileReference>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Reads an exact published profile revision; unavailable references are rejected.</summary>
    Task<PublishedRoleProfile> GetAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    );
}
