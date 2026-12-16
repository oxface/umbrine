using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal static class MembershipQueries
{
    internal static IQueryable<MembershipRow> ActiveAt(
        this IQueryable<MembershipRow> memberships,
        DateTimeOffset now
    ) =>
        memberships.Where(item =>
            item.IsActive && (item.SuspensionAt == null || item.SuspensionAt > now)
        );

    internal static IQueryable<MembershipRow> InactiveAt(
        this IQueryable<MembershipRow> memberships,
        DateTimeOffset now
    ) => memberships.Where(item => !item.IsActive || item.SuspensionAt <= now);

    // Membership transitions and permission writes take the same tenant-scoped row lock.
    internal static async Task<MembershipRow?> FindForUpdateAsync(
        AccessDbContext db,
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var rows = await db
            .Memberships.FromSql(
                $"SELECT * FROM access.memberships WHERE \"OrganizationId\" = {organizationId} AND \"UserId\" = {userId} FOR UPDATE"
            )
            .ToArrayAsync(cancellationToken);
        return rows.SingleOrDefault();
    }

    // Ordered locks keep competing administration decisions safe when administrators target one another.
    internal static async Task<MembershipRow?> FindTargetWithActorLockAsync(
        AccessDbContext db,
        MembershipRow administrator,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var rows = await db
            .Memberships.FromSql(
                $"SELECT * FROM access.memberships WHERE \"OrganizationId\" = {administrator.OrganizationId} AND \"UserId\" IN ({administrator.UserId}, {userId}) ORDER BY \"UserId\" FOR UPDATE"
            )
            .ToArrayAsync(cancellationToken);
        return rows.SingleOrDefault(row => row.UserId == userId);
    }

    // Includes suspended members for administration/history. Callers choose active-only discovery.
    internal static IQueryable<MemberWithAccount> InOrganization(
        AccessDbContext db,
        Guid organizationId,
        DateTimeOffset? activeAt = null
    )
    {
        var memberships = db.Memberships.AsNoTracking();
        if (activeAt is { } now)
            memberships = memberships.ActiveAt(now);

        return from membership in memberships
            join account in db.Accounts.AsNoTracking() on membership.UserId equals account.Id
            where membership.OrganizationId == organizationId
            select new MemberWithAccount
            {
                Membership = membership,
                DisplayName = account.DisplayName,
            };
    }
}

internal sealed class MemberWithAccount
{
    public required MembershipRow Membership { get; init; }
    public required string DisplayName { get; init; }
}
