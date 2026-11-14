using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Mentoring;

/// <summary>Projects assessor readiness after the caller has admitted the owning roadmap.</summary>
internal sealed class RoadmapAssessorDirectory(
    GrowthDbContext db,
    IPersonnelDirectory people,
    IBusinessResponsibilityReadiness readiness
)
{
    internal async Task<RoadmapAssessorSet> GetAsync(
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        var roadmap = await db
            .Roadmaps.AsNoTracking()
            .SingleAsync(x => x.Id == roadmapId, cancellationToken);
        var set = await db
            .RoadmapAssessorSets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.RoadmapId == roadmapId, cancellationToken);
        return await ProjectAsync(roadmap.Id, roadmap.State, set, cancellationToken);
    }

    internal async Task<RoadmapAssessorSet> ProjectAsync(
        Guid roadmapId,
        RoadmapState state,
        RoadmapAssessorSetRow? set,
        CancellationToken cancellationToken
    )
    {
        var directory = await people.ListAsync(cancellationToken);
        var assessors = new List<RoadmapAssessor>();
        foreach (
            var row in (set?.Assessors ?? [])
                .OrderBy(x => x.DisplayName, StringComparer.Ordinal)
                .ThenBy(x => x.UserId)
        )
        {
            var current = directory.SingleOrDefault(x => x.Id == row.PersonId);
            var ready =
                current is { IsAvailable: true }
                && current.UserId == row.UserId
                && await readiness.IsReadyAsync(
                    row.UserId,
                    GrowthPermissions.ApproveAssignedObjectives,
                    cancellationToken
                );
            assessors.Add(
                new(new(row.UserId, row.PersonId, current?.DisplayName ?? row.DisplayName), ready)
            );
        }

        return new(roadmapId, set?.Version ?? 0, state, assessors);
    }
}
