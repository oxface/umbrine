using Microsoft.EntityFrameworkCore;

namespace Umbrine.TimeReporting.Persistence;

internal static class ReportingPersonLock
{
    /// <summary>Serializes reporting mutations, including source changes, with closure until commit.</summary>
    internal static Task<int> AcquireAsync(
        TimeReportingDbContext db,
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var key = $"time-reporting:{db.OrganizationId:D}:{personId:D}";
        return db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }
}
