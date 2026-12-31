namespace Umbrine.Personnel.Contracts;

/// <summary>Checks employee-specific HR responsibility without revealing private Personnel profile fields.</summary>
/// <remarks>Tenant-scoped; requires active caller organization admission. Assignment is not a business permission: consumers must enforce their own operation permission. An HR assignee need not have their own linked Personnel profile.
/// Responsibility never covers the assignee's own record: an account that is or has ever been linked to the person is excluded even when assigned, so an unlink or relink does not restore HR authority over oneself.</remarks>
public interface IPersonnelResponsibilities
{
    /// <summary>Lists applied person IDs for which the active account is assigned HR responsibility, for consumer-owned resource query predicates. Inactive accounts return an empty snapshot.</summary>
    Task<IReadOnlyList<Guid>> ListResponsiblePersonIdsAsync(
        Guid userId,
        CancellationToken cancellationToken
    );

    /// <summary>Checks that the person is applied, the account has active membership and assigned HR responsibility, and the account was never linked to the person.</summary>
    Task<bool> IsResponsibleHrAsync(
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    );

    /// <summary>Returns when the account was last assigned HR responsibility for each listed person, from Personnel history.</summary>
    /// <remarks>Reads history only: callers first establish current responsibility through the operations above. People without a recorded assignment for the account are omitted.</remarks>
    Task<IReadOnlyDictionary<Guid, DateTimeOffset>> ListResponsibilityAssignedAtAsync(
        Guid userId,
        IReadOnlyCollection<Guid> personIds,
        CancellationToken cancellationToken
    );
}
