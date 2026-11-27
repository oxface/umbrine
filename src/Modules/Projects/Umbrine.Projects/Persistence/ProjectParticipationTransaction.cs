using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Umbrine.Projects.Persistence;

internal static class ProjectParticipationTransaction
{
    /// <summary>Serializes participation and catalogue lifecycle writes within the organization.</summary>
    internal static async Task<IDbContextTransaction> BeginAsync(
        ProjectsDbContext db,
        CancellationToken cancellationToken
    )
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var key = $"projects:participation:{db.OrganizationId:D}";
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
                cancellationToken
            );
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
