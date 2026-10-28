using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class OrganizationMemberDirectory(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization
) : IOrganizationMemberDirectory
{
    public async Task<IReadOnlyList<OrganizationMember>> ListActiveAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, false, cancellationToken);
        return await (
            from membership in db.Memberships.AsNoTracking()
            join account in db.Accounts.AsNoTracking() on membership.UserId equals account.Id
            where membership.OrganizationId == caller.OrganizationId && membership.IsActive
            orderby account.DisplayName, account.Id
            select new OrganizationMember(account.Id, account.DisplayName, membership.IsActive)
        ).ToArrayAsync(cancellationToken);
    }

    public async Task<OrganizationMember?> FindAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, false, cancellationToken);
        return await (
            from membership in db.Memberships.AsNoTracking()
            join account in db.Accounts.AsNoTracking() on membership.UserId equals account.Id
            where membership.OrganizationId == caller.OrganizationId && membership.UserId == userId
            select new OrganizationMember(account.Id, account.DisplayName, membership.IsActive)
        ).SingleOrDefaultAsync(cancellationToken);
    }
}
