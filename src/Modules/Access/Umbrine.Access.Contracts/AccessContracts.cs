namespace Umbrine.Access.Contracts;

public sealed record ExternalIdentity(string Issuer, string Subject);

public sealed record ApplicationUser(Guid Id, string DisplayName);

public sealed record OrganizationSummary(
    Guid Id,
    string Name,
    string Slug,
    long Version,
    bool CanAdminister,
    bool CanManageBusinessGrants
);

public sealed record OrganizationAdmission(Guid Id, string Slug);

public sealed record MembershipSummary(
    Guid UserId,
    string DisplayName,
    bool IsActive,
    bool CanAdminister,
    bool CanManageBusinessGrants,
    long Version
);

public sealed record OrganizationHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    long Version,
    string? Name,
    Guid? MemberUserId,
    bool? IsActive,
    bool? CanAdminister,
    bool? CanManageBusinessGrants,
    string? Slug,
    string? PreviousSlug
);

/// <summary>Called only after native authentication has validated the external identity.</summary>
public interface IAccountDirectory
{
    Task<ApplicationUser> FindOrRegisterAsync(
        ExternalIdentity identity,
        string? displayName,
        CancellationToken cancellationToken
    );
}

/// <summary>Global account work requires an actor; organization work also requires an admitted tenant.</summary>
public interface IOrganizationAccess
{
    Task<IReadOnlyList<OrganizationSummary>> ListAsync(CancellationToken cancellationToken);
    Task<OrganizationSummary> CreateAsync(string name, CancellationToken cancellationToken);
    Task<OrganizationAdmission?> ResolveAdmissionAsync(
        string address,
        CancellationToken cancellationToken
    );
    Task<OrganizationSummary> ChangeSlugAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );
    Task<OrganizationSummary> GetAsync(CancellationToken cancellationToken);
    Task<OrganizationSummary> RenameAsync(
        string name,
        long expectedVersion,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<MembershipSummary>> ListMembersAsync(CancellationToken cancellationToken);
    Task SuspendMembershipAsync(
        Guid userId,
        long expectedVersion,
        CancellationToken cancellationToken
    );
    Task<IReadOnlyList<OrganizationHistoryEntry>> GetHistoryAsync(
        CancellationToken cancellationToken
    );
}

public sealed class AccessDeniedException : Exception { }

public sealed class AccessConflictException : Exception { }

public sealed class AccessValidationException(string message) : Exception(message);

public sealed class OrganizationSlugUnavailableException : Exception { }
