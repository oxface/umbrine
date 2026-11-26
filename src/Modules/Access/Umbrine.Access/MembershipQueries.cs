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
