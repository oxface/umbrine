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

/// <summary>Evaluates and administers registered business grants in the selected organization.</summary>
/// <remarks>Every operation requires an identified human with active membership in the selected tenant;
/// missing admission throws <see cref="AccessDeniedException"/> rather than returning an empty grant set.
/// Technical administration alone grants no business permission. Evaluations are fresh per operation,
/// so callers may share a returned snapshot within one authorization decision, but must reevaluate
/// before a later operation, especially after inference or another external wait.</remarks>
public interface IBusinessPermissions
{
    /// <summary>Returns whether a registered permission is contributed by a direct grant or an active assigned role.</summary>
    /// <remarks>Unknown permissions return false after caller admission; an ungranted direct row does not deny a role contribution.</remarks>
    Task<bool> IsAllowedAsync(string permission, CancellationToken cancellationToken);

    /// <summary>Resolves the caller's distinct, registered effective permissions in ordinal order.</summary>
    /// <remarks>The snapshot is independent of tracked state and is not cached across authorization operations.</remarks>
    Task<IReadOnlyList<string>> ListMineAsync(CancellationToken cancellationToken);

    /// <summary>Lists the selected organization's catalogue, members, direct grants, roles and assignments.</summary>
    /// <remarks>Requires separate business-grant administration authority, otherwise throws <see cref="AccessDeniedException"/>.</remarks>
    Task<BusinessGrantAdministration> GetAdministrationAsync(CancellationToken cancellationToken);

    /// <summary>Changes one member's direct grant and atomically commits attributable audit history.</summary>
    /// <remarks>Requires business-grant administration. Unknown permissions or grants to inactive members fail validation;
    /// stale expected versions or concurrent changes throw <see cref="AccessConflictException"/>.
    /// The implementation owns its transaction; no changes are flushed or committed by the caller.</remarks>
    Task<BusinessPermissionGrant> ChangeAsync(
        Guid userId,
        ChangeBusinessGrant change,
        CancellationToken cancellationToken
    );
}
