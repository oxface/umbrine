using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Interviews.Reports;

internal static class InterviewReportQueries
{
    internal static bool IsWriteConflict(Exception error) =>
        error.GetBaseException()
            is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
                    or PostgresErrorCodes.SerializationFailure
                    or PostgresErrorCodes.LockNotAvailable
            };

    /// <summary>Stabilizes session grants/context and the author's evidence through adoption. Requires an open transaction.</summary>
    internal static async Task LockSourcesAsync(
        HiringDbContext db,
        Guid sessionId,
        Guid ownerId,
        CancellationToken cancellationToken
    )
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM hiring.interview_sessions WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {sessionId} FOR SHARE",
            cancellationToken
        );
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM hiring.interview_notes WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"SessionId\" = {sessionId} AND \"OwnerId\" = {ownerId} FOR SHARE",
            cancellationToken
        );
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM hiring.organization_interview_methods WHERE \"OrganizationId\" = {db.RequiredOrganization} FOR SHARE",
            cancellationToken
        );
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM hiring.personal_interview_methods WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"OwnerId\" = {ownerId} FOR SHARE",
            cancellationToken
        );
    }
}
