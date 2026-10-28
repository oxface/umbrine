namespace Umbrine.Access.Contracts;

public sealed record OrganizationMember(Guid UserId, string DisplayName, bool IsActive);

/// <summary>
/// Minimal admitted-organization directory for business modules. Consumers enforce their own
/// operation permissions before using it; no global account search or technical grants are exposed.
/// </summary>
public interface IOrganizationMemberDirectory
{
    Task<IReadOnlyList<OrganizationMember>> ListActiveAsync(CancellationToken cancellationToken);
    Task<OrganizationMember?> FindAsync(Guid userId, CancellationToken cancellationToken);
}
