using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<PagedResult<JobProfileReference>> ProfilesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await RequirePreparationCatalogueAsync(cancellationToken);
        return await jobProfiles.ListAsync(page, search, cancellationToken);
    }

    public async Task<PublishedJobProfile> ProfileAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        await RequirePreparationCatalogueAsync(cancellationToken);
        return await jobProfiles.GetAsync(slug, revision, cancellationToken);
    }

    public async Task<ReviewSetupSuggestions> SuggestionsAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var row = await RequiredAsync(id, cancellationToken);
        if (!(await AdmitAsync(row, cancellationToken)).Prepare)
            throw new AccessDeniedException();
        var linked = await personProfiles.CurrentAsync(
            row.PersonId,
            DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime),
            cancellationToken
        );
        var mentorIds = await db
            .RoadmapParticipants.AsNoTracking()
            .Where(x => x.PersonId == row.PersonId && x.Kind == RoadmapParticipantKind.Mentor)
            .Select(x => x.UserId)
            .ToArrayAsync(cancellationToken);
        var assessorIds = await (
            from assessor in db.RoadmapAssessors.AsNoTracking()
            join roadmap in db.Roadmaps.AsNoTracking() on assessor.RoadmapId equals roadmap.Id
            where roadmap.PersonId == row.PersonId && roadmap.State == RoadmapState.Active
            select assessor.UserId
        ).ToArrayAsync(cancellationToken);
        var directManager = await directManagers.CurrentAsync(row.PersonId, cancellationToken);
        var managerIds = directManager.LinkedUserId is { } managerId ? new[] { managerId } : [];
        var candidates = new List<ReviewParticipantSuggestion>();
        foreach (var user in mentorIds.Concat(assessorIds).Concat(managerIds).Distinct())
        {
            var member = await members.FindAsync(user, cancellationToken);
            if (
                member is not { IsActive: true }
                || (await people.FindByUserAsync(user, cancellationToken))?.Id == row.PersonId
            )
                continue;
            candidates.Add(
                new(
                    new(user, member.DisplayName),
                    mentorIds.Contains(user),
                    assessorIds.Contains(user),
                    await readiness.IsReadyAsync(
                        user,
                        PerformanceReviewPermissions.Contribute,
                        cancellationToken
                    ),
                    await readiness.IsReadyAsync(
                        user,
                        PerformanceReviewPermissions.Consolidate,
                        cancellationToken
                    ),
                    await readiness.IsReadyAsync(
                        user,
                        PerformanceReviewPermissions.Approve,
                        cancellationToken
                    ),
                    directManager.LinkedUserId == user
                )
            );
        }

        return new(
            linked
                .Select(x => new JobProfileReference(
                    x.Profile.Slug,
                    x.Profile.Revision,
                    x.Profile.Name
                ))
                .ToArray(),
            candidates,
            directManager.Person is { } manager
                ? new(manager.DisplayName, directManager.AsOf)
                : null
        );
    }

    private async Task RequirePreparationCatalogueAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Prepare,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }

    private async Task<JobProfileReference?> ResolveProfileAsync(
        JobProfileReference? reference,
        CancellationToken cancellationToken
    ) =>
        reference == null
            ? null
            : (
                await jobProfiles.GetAsync(reference.Slug, reference.Revision, cancellationToken)
            ).Reference;
}
