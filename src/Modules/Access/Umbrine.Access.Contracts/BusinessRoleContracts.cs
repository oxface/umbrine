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

// Role administration uses the same separate business-grant authority as direct grants.
public interface IBusinessRoles
{
    Task<BusinessRole> CreateAsync(CreateBusinessRole request, CancellationToken cancellationToken);
    Task<BusinessRole> UpdateAsync(
        string slug,
        UpdateBusinessRole request,
        CancellationToken cancellationToken
    );
    Task<BusinessRoleMembership> ChangeMemberAsync(
        string slug,
        Guid userId,
        ChangeBusinessRoleMembership request,
        CancellationToken cancellationToken
    );
}
