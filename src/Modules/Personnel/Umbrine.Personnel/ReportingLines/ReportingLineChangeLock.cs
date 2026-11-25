using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.ReportingLines;

internal static class ReportingLineChangeLock
{
    /// <summary>Serializes organization-wide manager graph and onboarding result writes within the caller's transaction.</summary>
    internal static Task<int> AcquireAsync(
        PersonnelDbContext db,
        CancellationToken cancellationToken
    )
    {
        var key = $"personnel-reporting-lines/{db.RequiredOrganization:D}";
        return db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }
}
