using Umbrine.Contracts;

namespace Umbrine.Access.Contracts;

public sealed record OperationsOrganization(
    Guid Id,
    string Name,
    string Slug,
    bool IsActive,
    bool IsDemo
);

/// <summary>Provides the Operator host with organization identities and availability, never memberships or business content.</summary>
/// <remarks>The Operator host must enforce workforce authorization before calling this directory.</remarks>
public interface IOrganizationOperationsDirectory
{
    /// <summary>Searches organization names and slugs and pages the results by name, then ID.</summary>
    Task<PagedResult<OperationsOrganization>> ListAsync(
        string? search,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the organization for its exact current slug, or null if there is no match.</summary>
    Task<OperationsOrganization?> FindAsync(string slug, CancellationToken cancellationToken);
}
