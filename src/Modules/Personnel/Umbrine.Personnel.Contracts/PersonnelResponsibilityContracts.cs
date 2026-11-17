namespace Umbrine.Personnel.Contracts;

/// <summary>Checks employee-specific HR responsibility without revealing private Personnel profile fields.</summary>
/// <remarks>Tenant-scoped; requires active caller organization admission. Assignment is not a business permission: consumers must enforce their own operation permission. An HR assignee need not have their own linked Personnel profile.</remarks>
public interface IPersonnelResponsibilities
{
    /// <summary>Lists applied person IDs for which the active account is assigned HR responsibility, for consumer-owned resource query predicates. Inactive accounts return an empty snapshot.</summary>
    Task<IReadOnlyList<Guid>> ListResponsiblePersonIdsAsync(
        Guid userId,
        CancellationToken cancellationToken
    );

    /// <summary>Checks that the person is applied and the account has active membership and assigned HR responsibility.</summary>
    Task<bool> IsResponsibleHrAsync(
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    );
}
