namespace Umbrine.Access.Contracts;

public sealed record ExternalIdentity(string Issuer, string Subject);

public sealed record ApplicationUser(Guid Id, string DisplayName);

public sealed record OrganizationSummary(
    Guid Id,
    string Name,
    string Slug,
    long Version,
    bool CanAdminister,
    bool CanManageBusinessGrants,
    bool IsDemo = false
);

public sealed record OrganizationAdmission(Guid Id, string Slug);

public sealed record MembershipSummary(
    Guid UserId,
    string DisplayName,
    bool IsActive,
    bool CanAdminister,
    bool CanManageBusinessGrants,
    long Version,
    DateTimeOffset? SuspensionAt
);

public sealed record ScheduleMembershipSuspension(
    long ExpectedVersion,
    DateOnly Date,
    TimeOnly Time,
    string TimeZoneId
);

public sealed record ReadmitMembership(long ExpectedVersion, string Reason);

public sealed record ChangeMembershipAuthority(long ExpectedVersion, bool IsGranted);

public sealed record OrganizationHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    AccessHistoryDetails Details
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

    /// <summary>Creates a separate demo organization with sample calendar data and no implicit funding.</summary>
    Task<OrganizationSummary> CreateDemoAsync(string name, CancellationToken cancellationToken);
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

    /// <summary>Returns today's date in the admitted organization's time zone for an active member.</summary>
    /// <remarks>Reads the time zone only; does not load the working calendar or organization structure.</remarks>
    Task<DateOnly> GetBusinessDateAsync(CancellationToken cancellationToken);

    /// <summary>Reads the admitted organization's shared business calendar for an active member.</summary>
    Task<WorkingCalendar> GetWorkingCalendarAsync(CancellationToken cancellationToken);

    /// <summary>Reads shared and location holidays together from the admitted organization's calendar.</summary>
    Task<WorkingCalendar> GetWorkingCalendarConfigurationAsync(CancellationToken cancellationToken);

    /// <summary>Replaces calendar settings for an active administrator with the current organization version.</summary>
    Task<WorkingCalendar> SaveWorkingCalendarAsync(
        SaveWorkingCalendar request,
        CancellationToken cancellationToken
    );
    Task<OrganizationSummary> RenameAsync(
        string name,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Lists membership administration state to either kind of workspace administrator.</summary>
    Task<IReadOnlyList<MembershipSummary>> ListMembersAsync(CancellationToken cancellationToken);

    /// <summary>Lets a technical administrator change technical administration on an active membership.</summary>
    Task ChangeTechnicalAdministrationAsync(
        Guid userId,
        ChangeMembershipAuthority request,
        CancellationToken cancellationToken
    );

    /// <summary>Lets a grant administrator change business grant authority on an active membership.</summary>
    Task ChangeBusinessGrantAuthorityAsync(
        Guid userId,
        ChangeMembershipAuthority request,
        CancellationToken cancellationToken
    );

    Task SuspendMembershipAsync(
        Guid userId,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>Schedules an active membership's cutoff using the organization's working calendar time zone.</summary>
    Task ScheduleMembershipSuspensionAsync(
        Guid userId,
        ScheduleMembershipSuspension request,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels a future cutoff with the matching membership version.</summary>
    Task CancelMembershipSuspensionAsync(
        Guid userId,
        long expectedVersion,
        CancellationToken cancellationToken
    );

    /// <summary>
    /// An active technical administrator readmits a suspended membership at its expected version.
    /// Retained direct grants, role assignments and administrative authority are withdrawn in the
    /// same transaction as readmission and its audit. The account and Personnel links are untouched.
    /// </summary>
    Task ReadmitMembershipAsync(
        Guid userId,
        ReadmitMembership request,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<OrganizationHistoryEntry>> GetHistoryAsync(
        CancellationToken cancellationToken
    );
}

public sealed class AccessDeniedException : Exception { }

public sealed class AccessConflictException : Exception { }

public sealed class AccessValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public sealed class OrganizationSlugUnavailableException : Exception { }

/// <summary>A daily write allowance was exhausted; the rejected write committed nothing.</summary>
public sealed class AccessLimitExceededException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
