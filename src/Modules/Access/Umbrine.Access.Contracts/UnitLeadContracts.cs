namespace Umbrine.Access.Contracts;

public sealed record UnitLeadCandidate(Guid Id, string DisplayName, string Slug);

public sealed record UnitLeadAssignment(
    Guid Id,
    Guid UnitId,
    Guid PersonId,
    string PersonName,
    string? Title,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    DateTimeOffset? CancelledAt
);

public sealed record ScheduleUnitLead(
    Guid PersonId,
    string? Title,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    long ExpectedVersion
);

public sealed record EndUnitLead(DateOnly EndsOn, long ExpectedVersion);

public sealed record CancelScheduledUnitLead(long ExpectedVersion);

/// <summary>Provides the minimum Personnel identity data needed to select a unit lead.</summary>
public interface IUnitLeadDirectory
{
    Task<IReadOnlyList<UnitLeadCandidate>> ListEligibleAsync(CancellationToken cancellationToken);
}

/// <summary>Manages the dated accountable lead of an organizational unit.</summary>
public interface IOrganizationUnitLeads
{
    Task<IReadOnlyList<UnitLeadCandidate>> ListCandidatesAsync(CancellationToken cancellationToken);

    Task<OrganizationStructureWorkspace> ScheduleAsync(
        Guid unitId,
        ScheduleUnitLead request,
        CancellationToken cancellationToken
    );

    Task<OrganizationStructureWorkspace> EndAsync(
        Guid unitId,
        Guid assignmentId,
        EndUnitLead request,
        CancellationToken cancellationToken
    );

    Task<OrganizationStructureWorkspace> CancelAsync(
        Guid unitId,
        Guid assignmentId,
        CancelScheduledUnitLead request,
        CancellationToken cancellationToken
    );
}
