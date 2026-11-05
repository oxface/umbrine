using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings;

internal static class OpeningsQueries
{
    internal static IQueryable<Opening> Current(HiringDbContext db) => db.Openings.AsNoTracking();

    /// <summary>Serializes blueprint insertion/adoption and prevents concurrent Opening edits in the caller's transaction.</summary>
    internal static async Task LockAsync(
        HiringDbContext db,
        string slug,
        CancellationToken cancellationToken
    )
    {
        _ =
            await db
                .Database.SqlQuery<Guid?>(
                    $"SELECT \"Id\" AS \"Value\" FROM hiring.openings WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Slug\" = {slug} FOR UPDATE"
                )
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new OpeningNotFoundException();
    }
}
