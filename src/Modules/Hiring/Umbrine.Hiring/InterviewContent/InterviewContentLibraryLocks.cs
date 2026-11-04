using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent;

/// <summary>Serializes assisted library adoption within an organization; callers own the transaction.</summary>
internal sealed class InterviewContentLibraryLocks(HiringDbContext db)
{
    internal async Task LockAsync(CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Library adoption requires an open transaction.");
        var key = "umbrine:hiring-content:" + db.RequiredOrganizationKey;
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }
}
