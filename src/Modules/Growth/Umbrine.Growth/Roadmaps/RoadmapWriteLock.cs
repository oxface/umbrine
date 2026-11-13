using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Roadmaps;

/// <summary>Serializes closure with plan, objective and assessment writes in the caller's transaction.</summary>
/// <remarks>Requires prior source authorization. Always lock the roadmap before an objective;
/// returns fresh state without flushing or committing the caller's changes.</remarks>
internal static class RoadmapWriteLock
{
    internal static async Task<Roadmap> AcquireAsync(
        GrowthDbContext db,
        Guid roadmapId,
        CancellationToken cancellationToken
    )
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM growth.roadmaps WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {roadmapId} FOR UPDATE",
            cancellationToken
        );
        var tracked = db.Roadmaps.Local.SingleOrDefault(x => x.Id == roadmapId);
        if (tracked is not null)
            db.Entry(tracked).State = EntityState.Detached;
        return await db.Roadmaps.SingleOrDefaultAsync(x => x.Id == roadmapId, cancellationToken)
            ?? throw new GrowthNotFoundException();
    }
}
