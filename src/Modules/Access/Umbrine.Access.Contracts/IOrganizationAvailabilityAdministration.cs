using Umbrine.Contracts;

namespace Umbrine.Access.Contracts;

/// <summary>Staff-controlled admission for an entire organization.</summary>
public sealed record OrganizationAvailabilityState(bool IsActive, long Version);

public sealed record ChangeOrganizationAvailability(
    bool IsActive,
    long ExpectedVersion,
    string Reason
);

public sealed record OrganizationAvailabilityOperator(
    string Issuer,
    string Subject,
    string DisplayName
);

public sealed record OrganizationAvailabilityChangedV1(
    string ActorName,
    string Issuer,
    string Subject,
    string Reason,
    OrganizationAvailabilityState Before,
    OrganizationAvailabilityState After
);

public sealed record OrganizationAvailabilityHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    OrganizationAvailabilityChangedV1? Details
);

/// <summary>Operator-host operations for organization-level customer admission and its history.</summary>
public interface IOrganizationAvailabilityAdministration
{
    Task<OrganizationAvailabilityState> GetAsync(
        Guid organizationId,
        CancellationToken cancellationToken
    );

    Task<OrganizationAvailabilityState> ChangeAsync(
        Guid organizationId,
        ChangeOrganizationAvailability change,
        OrganizationAvailabilityOperator staff,
        CancellationToken cancellationToken
    );

    Task<PagedResult<OrganizationAvailabilityHistoryEntry>> HistoryAsync(
        Guid organizationId,
        PageRequest page,
        CancellationToken cancellationToken
    );
}

public sealed class OrganizationAvailabilityConflictException : Exception { }
