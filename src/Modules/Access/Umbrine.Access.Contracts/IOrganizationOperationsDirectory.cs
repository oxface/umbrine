using Umbrine.Contracts;

namespace Umbrine.Access.Contracts;

public sealed record OperationsOrganization(
    Guid Id,
    string Name,
    string Slug,
    bool IsActive,
    bool IsDemo
);

// Operator-host composition only. This projection contains no memberships or business content.
public interface IOrganizationOperationsDirectory
{
    Task<PagedResult<OperationsOrganization>> ListAsync(
        string? search,
        PageRequest page,
        CancellationToken token
    );
    Task<OperationsOrganization?> FindAsync(string slug, CancellationToken token);
}
