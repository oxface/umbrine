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

    /// <summary>Reads the admitted organization's memberships for the supplied accounts only.</summary>
    /// <remarks>Includes suspended memberships with <see cref="OrganizationMember.IsActive"/> false;
    /// accounts without a membership are omitted. The caller's active admission is checked first,
    /// even for an empty set.</remarks>
    Task<IReadOnlyList<OrganizationMember>> ListByUserIdAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken
    );

    /// <summary>Lists accounts whose membership in the admitted organization is not currently active.</summary>
    /// <remarks>Returns account IDs only. Memberships are retained after suspension, so consumers
    /// can exclude unavailable accounts in their own queries without reading every active member.</remarks>
    Task<IReadOnlyList<Guid>> ListInactiveUserIdsAsync(CancellationToken cancellationToken);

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
