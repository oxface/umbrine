using Gloaming.ActorIdentity;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria;

internal sealed class HiringAccess(IBusinessPermissions permissions, IActorContextAccessor actors)
{
    internal Guid UserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParse(actor.Id!.Value, out var id)
            ? id
            : throw new AccessDeniedException();

    internal async Task RequireAsync(bool maintain, CancellationToken token)
    {
        if (await permissions.IsAllowedAsync(HiringPermissions.Maintain, token))
            return;
        if (!maintain && await permissions.IsAllowedAsync(HiringPermissions.View, token))
            return;
        throw new AccessDeniedException();
    }
}
