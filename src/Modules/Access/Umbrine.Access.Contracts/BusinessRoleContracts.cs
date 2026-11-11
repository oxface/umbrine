namespace Umbrine.Access.Contracts;

public sealed record BusinessRole(
    Guid Id,
    string Slug,
    string Name,
    IReadOnlyList<string> Permissions,
    bool IsActive,
    long Version
);

public sealed record BusinessRoleMembership(
    Guid RoleId,
    Guid UserId,
    bool IsAssigned,
    long Version
);

public sealed record CreateBusinessRole(string Name, string[] Permissions);

public sealed record UpdateBusinessRole(
    string Name,
    string[] Permissions,
    bool IsActive,
    long ExpectedVersion
);

public sealed record ChangeBusinessRoleMembership(bool IsAssigned, long ExpectedVersion);

/// <summary>Maintains reusable business roles and explicit member assignments in the selected organization.</summary>
/// <remarks>Requires an identified active human with business-grant administration authority;
/// technical administration alone is insufficient. Each write owns its transaction and commits audit
/// with the role change. Invalid names/permissions or assigning inactive roles/members fail validation.
/// Missing admission throws <see cref="AccessDeniedException"/>; stale versions and concurrent changes
/// throw <see cref="AccessConflictException"/>. Deactivating a role removes its contribution without deleting history.</remarks>
public interface IBusinessRoles
{
    /// <summary>Creates an active named role containing registered business permissions.</summary>
    Task<BusinessRole> CreateAsync(CreateBusinessRole request, CancellationToken cancellationToken);

    /// <summary>Replaces a role's name, permission set and active state at its expected version.</summary>
    Task<BusinessRole> UpdateAsync(
        string slug,
        UpdateBusinessRole request,
        CancellationToken cancellationToken
    );

    /// <summary>Assigns or revokes one member's role contribution at the assignment's expected version.</summary>
    Task<BusinessRoleMembership> ChangeMemberAsync(
        string slug,
        Guid userId,
        ChangeBusinessRoleMembership request,
        CancellationToken cancellationToken
    );
}
