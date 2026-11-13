using Gloaming.ActorIdentity;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Roadmaps;

internal sealed class RoadmapAuthorization(
    IBusinessPermissions permissions,
    IPersonnelDirectory people,
    IActorContextAccessor actors
)
{
    internal async Task<PersonnelDirectoryEntry> RequireSelfAsync(
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(GrowthPermissions.ManageOwnRoadmap, cancellationToken)
        )
            throw new AccessDeniedException();
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var userId))
            throw new AccessDeniedException();
        return await people.FindByUserAsync(userId, cancellationToken)
            ?? throw new GrowthValidationException("growth.roadmap.person-link-required");
    }
}
