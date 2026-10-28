namespace Umbrine.Access.Contracts;

// Modules register their own vocabulary. This first grant scope covers the selected organization.
public sealed record BusinessPermissionDefinition(string Key);

public sealed record BusinessPermissionGrant(
    Guid UserId,
    string Permission,
    bool IsGranted,
    long Version
);

public sealed record GrantMember(Guid UserId, string DisplayName, bool IsActive);

public sealed record BusinessGrantAdministration(
    IReadOnlyList<BusinessPermissionDefinition> Permissions,
    IReadOnlyList<GrantMember> Members,
    IReadOnlyList<BusinessPermissionGrant> Grants,
    IReadOnlyList<BusinessRole> Roles,
    IReadOnlyList<BusinessRoleMembership> RoleMemberships
);

public sealed record ChangeBusinessGrant(string Permission, bool IsGranted, long ExpectedVersion);

public interface IBusinessPermissions
{
    Task<bool> IsAllowedAsync(string permission, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> ListMineAsync(CancellationToken cancellationToken);
    Task<BusinessGrantAdministration> GetAdministrationAsync(CancellationToken cancellationToken);
    Task<BusinessPermissionGrant> ChangeAsync(
        Guid userId,
        ChangeBusinessGrant change,
        CancellationToken cancellationToken
    );
}
