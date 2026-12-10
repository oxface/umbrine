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

/// <summary>Provides Personnel eligibility and identity for unit leads in the selected organization.</summary>
/// <remarks>Callers establish tenant admission and assignment authority. A person must be recorded;
/// if linked to an account, that account must be an active member.</remarks>
public interface IUnitLeadDirectory
{
    /// <summary>Lists eligible people ordered by recorded display name, then by person ID.</summary>
    Task<IReadOnlyList<UnitLeadCandidate>> ListEligibleAsync(CancellationToken cancellationToken);

    /// <summary>Looks up the selected person only; returns null if absent or ineligible.</summary>
    Task<UnitLeadCandidate?> FindEligibleAsync(Guid personId, CancellationToken cancellationToken);
}

/// <summary>Manages the dated accountable lead of an organizational unit.</summary>
/// <remarks>Requires an active member with the Assign organizational unit leads business grant.
/// Writes use the expected structure version and commit changes with their audit records.</remarks>
public interface IOrganizationUnitLeads
{
    /// <summary>Returns the eligible Personnel identities for the lead picker.</summary>
    Task<IReadOnlyList<UnitLeadCandidate>> ListCandidatesAsync(CancellationToken cancellationToken);

    /// <summary>Checks the selected person's current eligibility and schedules a lead or handover.</summary>
    /// <exception cref="AccessDeniedException">The caller lacks active membership or the assignment grant.</exception>
    /// <exception cref="AccessValidationException">
    /// The person is absent or ineligible, the unit is not an active department or business unit,
    /// the trimmed title exceeds 100 characters or contains control characters, the start precedes the
    /// organization's local business date, the inclusive end precedes the start, or the period overlaps
    /// an existing assignment that starts on or after the requested start.
    /// </exception>
    /// <exception cref="AccessConflictException">The expected structure version is stale or a concurrent write conflicts.</exception>
    Task<OrganizationStructureWorkspace> ScheduleAsync(
        Guid unitId,
        ScheduleUnitLead request,
        CancellationToken cancellationToken
    );

    /// <summary>Records the inclusive last day of the assignment.</summary>
    Task<OrganizationStructureWorkspace> EndAsync(
        Guid unitId,
        Guid assignmentId,
        EndUnitLead request,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels an upcoming assignment and restores its predecessor where the schedule permits.</summary>
    Task<OrganizationStructureWorkspace> CancelAsync(
        Guid unitId,
        Guid assignmentId,
        CancelScheduledUnitLead request,
        CancellationToken cancellationToken
    );
}
