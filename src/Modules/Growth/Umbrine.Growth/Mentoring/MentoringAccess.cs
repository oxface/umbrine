using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Mentoring;

/// <summary>Evaluates live capabilities and Growth-owned relationships; never caches an admission decision.</summary>
internal sealed class MentoringAccess(
    IBusinessPermissions permissions,
    IPersonnelDirectory people,
    IActorContextAccessor actors,
    GrowthDbContext db
)
{
    internal async Task RequireCoordinatorAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                GrowthPermissions.CoordinateMentoring,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }

    internal async Task<PersonnelDirectoryEntry> RequireReaderAsync(
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(
                GrowthPermissions.ViewAssignedRoadmaps,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var userId))
            throw new AccessDeniedException();
        return await people.FindByUserAsync(userId, cancellationToken)
            ?? throw new AccessDeniedException();
    }

    internal async Task<PersonnelDirectoryEntry> RequireAssignedAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        var reader = await RequireReaderAsync(cancellationToken);
        var subject = await FindPersonAsync(personSlug, cancellationToken);
        if (!await Assignments(reader).AnyAsync(x => x.PersonId == subject.Id, cancellationToken))
            throw new GrowthNotFoundException();
        return subject;
    }

    internal IQueryable<RoadmapParticipantRow> Assignments(PersonnelDirectoryEntry reader) =>
        db
            .RoadmapParticipants.AsNoTracking()
            .Where(x => x.UserId == reader.UserId && x.ParticipantPersonId == reader.Id);

    internal async Task<PersonnelDirectoryEntry> FindPersonAsync(
        string personSlug,
        CancellationToken cancellationToken
    ) =>
        (await people.ListAsync(cancellationToken)).SingleOrDefault(x => x.Slug == personSlug)
        ?? throw new GrowthNotFoundException();
}
