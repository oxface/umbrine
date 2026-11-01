using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria;

namespace Umbrine.Hiring.Persistence;

/// <summary>Owns PostgreSQL row locks for reusable Hiring definitions.</summary>
/// <remarks>The caller owns the open transaction. Shared locks protect source admission;
/// exclusive locks protect criterion adoption. NOWAIT produces a business conflict on contention.</remarks>
internal sealed class HiringDefinitionLocks(HiringDbContext db)
{
    internal Task LockOpeningTypesForReadAsync(
        IEnumerable<string> slugs,
        CancellationToken cancellationToken
    ) =>
        WithLockConflictAsync(async () =>
        {
            EnsureTransaction();
            var ordered = OrderSlugs(slugs);
            if (ordered.Length == 0)
                return;

            await db
                .OpeningTypes.FromSqlInterpolated(
                    $"SELECT * FROM hiring.opening_types WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Slug\" = ANY({ordered}) ORDER BY \"Slug\" FOR SHARE NOWAIT"
                )
                .AsNoTracking()
                .ToArrayAsync(cancellationToken);
        });

    /// <summary>Locks a type for reading and returns its fresh persisted aggregate version.</summary>
    internal async Task<long> LockOpeningTypeForReadAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await LockOpeningTypesForReadAsync([slug], cancellationToken);
        return await db
                .OpeningTypes.AsNoTracking()
                .Where(x => x.Slug == slug)
                .Select(x => (long?)x.Version)
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new HiringConflictException();
    }

    internal Task LockCriteriaForReadAsync(
        IEnumerable<string> slugs,
        CancellationToken cancellationToken
    ) =>
        WithLockConflictAsync(async () =>
        {
            EnsureTransaction();
            var ordered = OrderSlugs(slugs);
            if (ordered.Length == 0)
                return;

            await db
                .Criteria.FromSqlInterpolated(
                    $"SELECT * FROM hiring.criteria WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Slug\" = ANY({ordered}) ORDER BY \"Slug\" FOR SHARE NOWAIT"
                )
                .AsNoTracking()
                .ToArrayAsync(cancellationToken);
        });

    /// <summary>Returns a locked, refreshed tracked criterion, or conflicts if it no longer exists.</summary>
    internal async Task<AssessmentCriterion> GetCriterionForUpdateAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        AssessmentCriterion? criterion = null;
        await WithLockConflictAsync(async () =>
        {
            EnsureTransaction();
            criterion = await db
                .Criteria.FromSqlInterpolated(
                    $"SELECT * FROM hiring.criteria WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Slug\" = {slug} FOR UPDATE NOWAIT"
                )
                .SingleOrDefaultAsync(cancellationToken);
            if (criterion is not null)
                await db.Entry(criterion).ReloadAsync(cancellationToken);
        });
        return criterion ?? throw new HiringConflictException();
    }

    private void EnsureTransaction()
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Definition locks require a transaction.");
    }

    private static string[] OrderSlugs(IEnumerable<string> slugs) =>
        slugs.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    private static async Task WithLockConflictAsync(Func<Task> action)
    {
        try
        {
            await action();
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
