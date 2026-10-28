using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal static class MembershipQueries
{
    // Includes suspended members for administration/history. Callers choose active-only discovery.
    internal static IQueryable<MemberWithAccount> InOrganization(
        AccessDbContext db,
        Guid organizationId
    ) =>
        from membership in db.Memberships.AsNoTracking()
        join account in db.Accounts.AsNoTracking() on membership.UserId equals account.Id
        where membership.OrganizationId == organizationId
        select new MemberWithAccount { Membership = membership, DisplayName = account.DisplayName };
}

internal sealed class MemberWithAccount
{
    public required MembershipRow Membership { get; init; }
    public required string DisplayName { get; init; }
}
