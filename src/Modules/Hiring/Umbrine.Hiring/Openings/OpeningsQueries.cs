using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings;

internal static class OpeningsQueries
{
    internal static IQueryable<Opening> Current(HiringDbContext db) => db.Openings.AsNoTracking();

    /// <summary>Resolves the immutable address or any retained code alias within the current organization.</summary>
    internal static IQueryable<Opening> ForSlug(HiringDbContext db, string slug)
    {
        var address = slug.Trim().ToLowerInvariant();
        return db.Openings.Where(x => x.Slug == address || x.Addresses.Any(a => a.Slug == address));
    }

    /// <summary>Serializes blueprint insertion/adoption and prevents concurrent Opening edits in the caller's transaction.</summary>
    internal static async Task LockAsync(
        HiringDbContext db,
        string slug,
        CancellationToken cancellationToken
    )
    {
        var id =
            await ForSlug(db, slug).Select(x => (Guid?)x.Id).SingleOrDefaultAsync(cancellationToken)
            ?? throw new OpeningNotFoundException();

        _ =
            await db
                .Database.SqlQuery<Guid?>(
                    $"SELECT \"Id\" AS \"Value\" FROM hiring.openings WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} FOR UPDATE"
                )
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new OpeningNotFoundException();
    }
}
