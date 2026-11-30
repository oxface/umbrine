using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class OrganizationMemberDirectory(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization,
    TimeProvider clock
) : IOrganizationMemberDirectory
{
    public async Task<IReadOnlyList<OrganizationMember>> ListActiveAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, cancellationToken);
        var now = clock.GetUtcNow();
        return await (
            from member in MembershipQueries.InOrganization(db, caller.OrganizationId, now)
            orderby member.DisplayName, member.Membership.UserId
            select new OrganizationMember(
                member.Membership.UserId,
                member.DisplayName,
                true,
                member.Membership.ReadmissionId
            )
        ).ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationMemberWithRoles>> ListActiveWithRolesAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, cancellationToken);
        var now = clock.GetUtcNow();
        var active = await (
            from member in MembershipQueries.InOrganization(db, caller.OrganizationId, now)
            orderby member.DisplayName, member.Membership.UserId
            select new { member.Membership.UserId, member.DisplayName }
        ).ToArrayAsync(cancellationToken);
        var roles = await BusinessRoleQueries
            .ActiveAssignments(db, caller.OrganizationId, now)
            .OrderBy(x => x.Role.Name)
            .ThenBy(x => x.Role.Id)
            .Select(x => new
            {
                x.UserId,
                x.Role.Id,
                x.Role.Name,
            })
            .ToArrayAsync(cancellationToken);
        var byMember = roles.ToLookup(x => x.UserId);
        return active
            .Select(member => new OrganizationMemberWithRoles(
                member.UserId,
                member.DisplayName,
                byMember[member.UserId].Select(role => new MemberRole(role.Id, role.Name)).ToArray()
            ))
            .ToArray();
    }

    public async Task<OrganizationMember?> FindAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, cancellationToken);
        var now = clock.GetUtcNow();
        return await (
            from member in MembershipQueries.InOrganization(db, caller.OrganizationId)
            where member.Membership.UserId == userId
            select new OrganizationMember(
                member.Membership.UserId,
                member.DisplayName,
                member.Membership.IsActiveAt(now),
                member.Membership.ReadmissionId
            )
        ).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<OrganizationMembershipAccess?> FindAccessAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, cancellationToken);
        var now = clock.GetUtcNow();
        return await (
            from membership in db.Memberships.AsNoTracking()
            join organization in db.Organizations.AsNoTracking()
                on membership.OrganizationId equals organization.Id
            where membership.OrganizationId == caller.OrganizationId && membership.UserId == userId
            select new OrganizationMembershipAccess(
                membership.IsActiveAt(now),
                membership.SuspensionAt,
                organization.TimeZoneId
            )
        ).SingleOrDefaultAsync(cancellationToken);
    }
}
