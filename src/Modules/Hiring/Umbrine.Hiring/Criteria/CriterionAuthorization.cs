using Gloaming.ActorIdentity;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria;

/// <summary>Checks criterion permissions for the current organization and identifies the human author.</summary>
internal sealed class CriterionAuthorization(
    IBusinessPermissions permissions,
    IActorContextAccessor actors
)
{
    internal Guid CurrentUserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParse(actor.Id!.Value, out var userId)
            ? userId
            : throw new AccessDeniedException();

    /// <summary>Requires criterion viewing or maintenance authority; technical administration grants neither.</summary>
    internal async Task EnsureCanViewCriteriaAsync(CancellationToken cancellationToken)
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        if (
            effective.Contains(HiringPermissions.Maintain)
            || effective.Contains(HiringPermissions.View)
        )
            return;
        throw new AccessDeniedException();
    }

    /// <summary>Requires criterion maintenance authority, including proposal adoption and publication.</summary>
    internal async Task EnsureCanMaintainCriteriaAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(HiringPermissions.Maintain, cancellationToken))
            throw new AccessDeniedException();
    }
}
