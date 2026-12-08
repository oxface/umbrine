using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal enum DailyWriteKind
{
    OrganizationChange = 1,
    Invitation = 2,
}

/// <summary>
/// Enforces the v1 daily write limits per UTC calendar day: organization creates, renames and
/// address changes per acting account, and invitations per organization (revoked ones still count).
/// </summary>
internal static class DailyWriteAllowance
{
    internal const int OrganizationChangesPerAccount = 5;
    internal const int InvitationsPerOrganization = 50;

    /// <summary>
    /// Consumes one write of <paramref name="kind"/> for <paramref name="subjectId"/> inside the
    /// caller's open transaction, immediately before it saves the accepted change. The upsert locks
    /// the day's usage row until commit or rollback, so a rejected or rolled-back write consumes
    /// nothing and concurrent writers cannot exceed the limit.
    /// </summary>
    /// <exception cref="AccessLimitExceededException">The day's allowance is exhausted.</exception>
    internal static async Task ConsumeAsync(
        AccessDbContext db,
        DailyWriteKind kind,
        Guid subjectId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var (limit, code) = kind switch
        {
            DailyWriteKind.OrganizationChange => (
                OrganizationChangesPerAccount,
                "organization.change-limit"
            ),
            DailyWriteKind.Invitation => (InvitationsPerOrganization, "invitation.daily-limit"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        var day = DateOnly.FromDateTime(now.UtcDateTime);

        var counts = await db
            .Database.SqlQuery<int>(
                $"""
                INSERT INTO access.daily_write_usage AS usage ("Kind", "SubjectId", "Day", "Count")
                VALUES ({(int)kind}, {subjectId}, {day}, 1)
                ON CONFLICT ("Kind", "SubjectId", "Day")
                DO UPDATE SET "Count" = usage."Count" + 1 WHERE usage."Count" < {limit}
                RETURNING usage."Count" AS "Value"
                """
            )
            .ToArrayAsync(cancellationToken);
        if (counts.Length == 0)
            throw new AccessLimitExceededException(code);
    }
}
