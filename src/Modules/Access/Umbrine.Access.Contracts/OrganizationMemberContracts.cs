namespace Umbrine.Access.Contracts;

public sealed record OrganizationMember(
    Guid UserId,
    string DisplayName,
    bool IsActive,
    Guid? ReadmissionId = null
);

public sealed record OrganizationMembershipAccess(
    bool IsActive,
    DateTimeOffset? SuspensionAt,
    string TimeZoneId
);

public sealed record MemberRole(Guid Id, string Name);

public sealed record OrganizationMemberWithRoles(
    Guid UserId,
    string DisplayName,
    IReadOnlyList<MemberRole> Roles
);

/// <summary>
/// Minimal admitted-organization directory for business modules. Consumers enforce their own
/// operation permissions before using it; no global account search or technical grants are exposed.
/// </summary>
public interface IOrganizationMemberDirectory
{
    Task<IReadOnlyList<OrganizationMember>> ListActiveAsync(CancellationToken cancellationToken);

    // Only active, explicitly assigned business role labels; no permission or administrative metadata.
    Task<IReadOnlyList<OrganizationMemberWithRoles>> ListActiveWithRolesAsync(
        CancellationToken cancellationToken
    );
    Task<OrganizationMember?> FindAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Reads access status for a known linked account in the admitted organization.</summary>
    Task<OrganizationMembershipAccess?> FindAccessAsync(
        Guid userId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists effective suspension times for the supplied linked accounts in this organization.</summary>
    /// <remarks>Includes completed scheduled suspensions after readmission, not future or cancelled suspensions.</remarks>
    Task<ILookup<Guid, DateTimeOffset>> ListSuspensionsAsync(
        Guid[] userIds,
        DateTimeOffset notBefore,
        CancellationToken cancellationToken
    );
}
