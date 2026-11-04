using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings.Preparation;

internal static class OpeningPreparationQueries
{
    internal static IQueryable<OpeningPreparation> ForOpening(HiringDbContext db, Guid openingId) =>
        db.OpeningPreparations.Where(x => x.OpeningId == openingId);

    /// <summary>Holds the Opening stable for a review until the caller's transaction completes; contention conflicts.</summary>
    internal static async Task<Opening> LockOpeningForReviewAsync(
        HiringDbContext db,
        string slug,
        CancellationToken cancellationToken
    )
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Opening review requires a transaction.");
        try
        {
            var id =
                await db
                    .Database.SqlQuery<Guid?>(
                        $"SELECT \"Id\" AS \"Value\" FROM hiring.openings WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Slug\" = {slug} FOR SHARE NOWAIT"
                    )
                    .SingleOrDefaultAsync(cancellationToken)
                ?? throw new OpeningNotFoundException();
            return await db
                .Openings.AsNoTracking()
                .AsSplitQuery()
                .SingleAsync(x => x.Id == id, cancellationToken);
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable }
            )
        {
            throw new HiringConflictException();
        }
    }
}
