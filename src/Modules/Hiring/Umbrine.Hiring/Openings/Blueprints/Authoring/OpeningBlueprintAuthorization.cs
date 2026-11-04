using Gloaming.ActorIdentity;
using Umbrine.Access.Contracts;

namespace Umbrine.Hiring.Openings.Blueprints.Authoring;

internal sealed class OpeningBlueprintAuthorization(
    OpeningAuthorization openings,
    IActorContextAccessor actors
)
{
    internal Guid CurrentUserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParse(actor.Id!.Value, out var id)
            ? id
            : throw new AccessDeniedException();

    internal Task EnsureCanMaintainAsync(CancellationToken cancellationToken) =>
        openings.EnsureCanMaintainOpeningsAsync(cancellationToken);
}
