namespace Umbrine.Access.Contracts;

/// <summary>Checks a named recipient's capability for a module-owned responsibility in the admitted organization.</summary>
/// <remarks>This module-to-module lookup exposes no grant or role details and has no HTTP endpoint.
/// The consuming module must first authorize its business operation and select the recipient from its
/// own responsibility. Access rechecks caller admission, recipient membership and effective direct/role
/// grants; unknown permissions and absent/inactive recipients return false.</remarks>
public interface IBusinessResponsibilityReadiness
{
    Task<bool> IsReadyAsync(Guid userId, string permission, CancellationToken cancellationToken);

    /// <summary>Lists eligible active members for one responsibility validated by the calling module.</summary>
    Task<IReadOnlyList<Guid>> ListReadyAsync(
        string permission,
        CancellationToken cancellationToken
    );

    /// <summary>Lists active members with at least one effective permission from every prerequisite group.</summary>
    Task<IReadOnlyList<Guid>> ListReadyForPrerequisitesAsync(
        IReadOnlyList<IReadOnlyList<string>> prerequisites,
        CancellationToken cancellationToken
    );
}
