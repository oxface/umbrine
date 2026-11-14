using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.Mentoring;

internal sealed class RoadmapAssessorReadership(
    GrowthDbContext db,
    RoadmapAuthorization owners,
    MentoringAccess access,
    RoadmapAssessorDirectory directory
) : IRoadmapAssessorReadership
{
    public async Task<RoadmapAssessorSet> OwnAsync(
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        var person = await owners.RequireSelfAsync(cancellationToken);
        if (
            !await db.Roadmaps.AnyAsync(
                x => x.Id == roadmapId && x.PersonId == person.Id,
                cancellationToken
            )
        )
            throw new GrowthNotFoundException();
        return await directory.GetAsync(roadmapId, cancellationToken);
    }

    public async Task<RoadmapAssessorSet> SharedAsync(
        string personSlug,
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        await access.RequireRoadmapAsync(personSlug, roadmapId, cancellationToken);
        return await directory.GetAsync(roadmapId, cancellationToken);
    }
}
