using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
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
            && !await permissions.IsAllowedAsync(
                GrowthPermissions.ApproveAssignedObjectives,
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
        var personWide = await ReaderAssignmentsAsync(reader, cancellationToken);
        var visible = await ReadableRoadmapsAsync(cancellationToken);
        if (
            !await personWide.AnyAsync(x => x.PersonId == subject.Id, cancellationToken)
            && !await visible.AnyAsync(x => x.PersonId == subject.Id, cancellationToken)
        )
            throw new GrowthNotFoundException();
        return subject;
    }

    internal async Task<IQueryable<RoadmapParticipantRow>> ReaderAssignmentsAsync(
        PersonnelDirectoryEntry reader,
        CancellationToken cancellationToken
    )
    {
        var canRead = await permissions.IsAllowedAsync(
            GrowthPermissions.ViewAssignedRoadmaps,
            cancellationToken
        );
        return db
            .RoadmapParticipants.AsNoTracking()
            .Where(x => canRead && x.UserId == reader.UserId && x.ParticipantPersonId == reader.Id);
    }

    internal async Task<IQueryable<Roadmap>> ReadableRoadmapsAsync(
        CancellationToken cancellationToken
    )
    {
        var reader = await RequireReaderAsync(cancellationToken);
        var canRead = await permissions.IsAllowedAsync(
            GrowthPermissions.ViewAssignedRoadmaps,
            cancellationToken
        );
        var canAssess = await permissions.IsAllowedAsync(
            GrowthPermissions.ApproveAssignedObjectives,
            cancellationToken
        );
        return db
            .Roadmaps.AsNoTracking()
            .Where(roadmap =>
                (
                    canRead
                    && db.RoadmapParticipants.Any(p =>
                        p.PersonId == roadmap.PersonId
                        && p.UserId == reader.UserId
                        && p.ParticipantPersonId == reader.Id
                    )
                )
                || (
                    canAssess
                    && roadmap.PersonId != reader.Id
                    && db.RoadmapAssessors.Any(a =>
                        a.RoadmapId == roadmap.Id
                        && a.UserId == reader.UserId
                        && a.PersonId == reader.Id
                    )
                )
            );
    }

    internal async Task<Roadmap> RequireRoadmapAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        var person = await FindPersonAsync(personSlug, cancellationToken);
        return await (await ReadableRoadmapsAsync(cancellationToken)).SingleOrDefaultAsync(
                x => x.PersonId == person.Id && x.Id == roadmapId,
                cancellationToken
            ) ?? throw new GrowthNotFoundException();
    }

    internal async Task<PersonnelDirectoryEntry> FindPersonAsync(
        string personSlug,
        CancellationToken cancellationToken
    ) =>
        (await people.ListAsync(cancellationToken)).SingleOrDefault(x => x.Slug == personSlug)
        ?? throw new GrowthNotFoundException();
}
