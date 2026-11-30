using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class BusinessPermissions(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization,
    IActorContextAccessor actors,
    TimeProvider clock,
    IOptions<BusinessPermissionCatalog> permissions
) : IBusinessPermissions, IBusinessResponsibilityReadiness
{
    private readonly Dictionary<string, BusinessPermissionDefinition> catalog =
        permissions.Value.Definitions.ToDictionary(x => x.Key, StringComparer.Ordinal);

    public async Task<bool> IsAllowedAsync(string permission, CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        return catalog.ContainsKey(permission)
            && (
                await Direct(db, member).ContainsAsync(permission, cancellationToken)
                || await AssignedRoles(db, member)
                    .AnyAsync(x => x.Permissions.Contains(permission), cancellationToken)
            );
    }

    public async Task<IReadOnlyList<string>> ListMineAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        var direct = await Direct(db, member).ToArrayAsync(cancellationToken);
        var roles = await AssignedRoles(db, member)
            .SelectMany(x => x.Permissions)
            .ToArrayAsync(cancellationToken);
        return direct
            .Concat(roles)
            .Where(catalog.ContainsKey)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    public async Task<bool> IsReadyAsync(
        Guid userId,
        string permission,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, cancellationToken);
        return catalog.ContainsKey(permission)
            && await EligibleMembers(db, caller.OrganizationId, permission, clock.GetUtcNow())
                .AnyAsync(id => id == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> ListReadyAsync(
        string permission,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, cancellationToken);
        return catalog.ContainsKey(permission)
            ? await EligibleMembers(db, caller.OrganizationId, permission, clock.GetUtcNow())
                .ToArrayAsync(cancellationToken)
            : [];
    }

    public async Task<IReadOnlyList<Guid>> ListReadyForPrerequisitesAsync(
        IReadOnlyList<IReadOnlyList<string>> prerequisites,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var caller = await authorization.RequireMemberAsync(db, cancellationToken);
        var now = clock.GetUtcNow();
        IQueryable<Guid>? ready = null;
        foreach (var alternatives in prerequisites)
        {
            var eligible = alternatives
                .Where(catalog.ContainsKey)
                .Select(permission => EligibleMembers(db, caller.OrganizationId, permission, now))
                .Aggregate(
                    (IQueryable<Guid>?)null,
                    (query, option) => query is null ? option : query.Union(option)
                );
            if (eligible is null)
                return [];

            ready = ready is null ? eligible : ready.Intersect(eligible);
        }

        return ready is null ? [] : await ready.ToArrayAsync(cancellationToken);
    }

    internal static IQueryable<Guid> EligibleMembers(
        AccessDbContext db,
        Guid organizationId,
        string permission,
        DateTimeOffset now
    )
    {
        var direct = db
            .BusinessGrants.AsNoTracking()
            .Where(grant =>
                grant.OrganizationId == organizationId
                && grant.Permission == permission
                && grant.IsGranted
            )
            .Select(grant => grant.UserId);
        var assigned = BusinessRoleQueries
            .ActiveAssignments(db, organizationId, now)
            .Where(assignment => assignment.Role.Permissions.Contains(permission))
            .Select(assignment => assignment.UserId);

        return db
            .Memberships.AsNoTracking()
            .ActiveAt(now)
            .Where(member =>
                member.OrganizationId == organizationId
                && (direct.Contains(member.UserId) || assigned.Contains(member.UserId))
            )
            .Select(member => member.UserId);
    }

    private static IQueryable<string> Direct(AccessDbContext db, MembershipRow member) =>
        db
            .BusinessGrants.AsNoTracking()
            .Where(x =>
                x.OrganizationId == member.OrganizationId
                && x.UserId == member.UserId
                && x.IsGranted
            )
            .Select(x => x.Permission);

    private IQueryable<BusinessRoleRow> AssignedRoles(AccessDbContext db, MembershipRow member) =>
        BusinessRoleQueries
            .ActiveAssignments(db, member.OrganizationId, clock.GetUtcNow())
            .Where(x => x.UserId == member.UserId)
            .Select(x => x.Role);

    public async Task<BusinessGrantAdministration> GetAdministrationAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var administrator = await authorization.RequireGrantAdministratorAsync(
            db,
            cancellationToken
        );
        var now = clock.GetUtcNow();
        var members = await (
            from member in MembershipQueries.InOrganization(db, administrator.OrganizationId)
            orderby member.DisplayName, member.Membership.UserId
            select new GrantMember(
                member.Membership.UserId,
                member.DisplayName,
                member.Membership.IsActiveAt(now)
            )
        ).ToArrayAsync(cancellationToken);
        var grants = await db
            .BusinessGrants.AsNoTracking()
            .Where(x => x.OrganizationId == administrator.OrganizationId)
            .OrderBy(x => x.UserId)
            .ThenBy(x => x.Permission)
            .Select(x => new BusinessPermissionGrant(
                x.UserId,
                x.Permission,
                x.IsGranted,
                x.Version
            ))
            .ToArrayAsync(cancellationToken);
        var roles = await db
            .BusinessRoles.AsNoTracking()
            .Where(x => x.OrganizationId == administrator.OrganizationId)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToArrayAsync(cancellationToken);
        var assignments = await db
            .BusinessRoleMemberships.AsNoTracking()
            .Where(x => x.OrganizationId == administrator.OrganizationId)
            .OrderBy(x => x.RoleId)
            .ThenBy(x => x.UserId)
            .Select(x => new BusinessRoleMembership(x.RoleId, x.UserId, x.IsAssigned, x.Version))
            .ToArrayAsync(cancellationToken);
        return new BusinessGrantAdministration(
            catalog.Values.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray(),
            members,
            grants,
            roles.Select(BusinessRoles.Summary).ToArray(),
            assignments
        );
    }

    public async Task<BusinessPermissionGrant> ChangeAsync(
        Guid userId,
        ChangeBusinessGrant change,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await authorization.RequireGrantAdministratorAsync(
            db,
            cancellationToken
        );

        if (!catalog.ContainsKey(change.Permission) || change.ExpectedVersion < 0)
            throw new AccessValidationException("permission.invalid");
        var target = await MembershipQueries.FindTargetWithActorLockAsync(
            db,
            administrator,
            userId,
            cancellationToken
        );
        await authorization.RequireGrantAdministratorAsync(db, cancellationToken);
        if (target is null)
            throw new AccessDeniedException();
        if (change.IsGranted && !target.IsActiveAt(clock.GetUtcNow()))
            throw new AccessValidationException("permission.member-inactive");

        var grant = await db.BusinessGrants.SingleOrDefaultAsync(
            x =>
                x.OrganizationId == administrator.OrganizationId
                && x.UserId == userId
                && x.Permission == change.Permission,
            cancellationToken
        );
        if ((grant?.Version ?? 0) != change.ExpectedVersion)
            throw new AccessConflictException();

        if (grant is null)
        {
            if (!change.IsGranted)
                return new BusinessPermissionGrant(userId, change.Permission, false, 0);

            grant = new BusinessGrantRow
            {
                OrganizationId = administrator.OrganizationId,
                UserId = userId,
                Permission = change.Permission,
            };
            db.BusinessGrants.Add(grant);
        }
        else if (grant.IsGranted == change.IsGranted)
            return Summary(grant);
        else
            grant.Version++;

        grant.IsGranted = change.IsGranted;
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            userId,
            administrator.OrganizationId,
            new BusinessPermissionChangedV1(
                grant.Version,
                userId,
                grant.Permission,
                grant.IsGranted
            )
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AccessConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new AccessConflictException();
        }

        return Summary(grant);
    }

    private static BusinessPermissionGrant Summary(BusinessGrantRow grant) =>
        new(grant.UserId, grant.Permission, grant.IsGranted, grant.Version);
}
