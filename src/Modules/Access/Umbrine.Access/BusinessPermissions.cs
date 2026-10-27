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
) : IBusinessPermissions
{
    private readonly Dictionary<string, BusinessPermissionDefinition> catalog =
        permissions.Value.Definitions.ToDictionary(x => x.Key, StringComparer.Ordinal);

    public async Task<bool> IsAllowedAsync(string permission, CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, false, cancellationToken);
        return catalog.ContainsKey(permission)
            && await db
                .BusinessGrants.AsNoTracking()
                .AnyAsync(
                    x =>
                        x.OrganizationId == member.OrganizationId
                        && x.UserId == member.UserId
                        && x.Permission == permission
                        && x.IsGranted,
                    cancellationToken
                );
    }

    public async Task<IReadOnlyList<string>> ListMineAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, false, cancellationToken);
        var grants = await db
            .BusinessGrants.AsNoTracking()
            .Where(x =>
                x.OrganizationId == member.OrganizationId
                && x.UserId == member.UserId
                && x.IsGranted
            )
            .Select(x => x.Permission)
            .ToArrayAsync(cancellationToken);
        return grants.Where(catalog.ContainsKey).Order(StringComparer.Ordinal).ToArray();
    }

    public async Task<BusinessGrantAdministration> GetAdministrationAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var administrator = await RequireAdministrator(db, cancellationToken);
        var members = await (
            from member in db.Memberships.AsNoTracking()
            join account in db.Accounts.AsNoTracking() on member.UserId equals account.Id
            where member.OrganizationId == administrator.OrganizationId
            orderby account.DisplayName, account.Id
            select new GrantMember(member.UserId, account.DisplayName, member.IsActive)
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
        return new BusinessGrantAdministration(
            catalog.Values.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray(),
            members,
            grants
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
        var administrator = await RequireAdministrator(db, cancellationToken);

        if (!catalog.ContainsKey(change.Permission) || change.ExpectedVersion < 0)
            throw new AccessValidationException(
                "Choose an available business permission and refresh its current version."
            );
        var target =
            await db
                .Memberships.AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.OrganizationId == administrator.OrganizationId && x.UserId == userId,
                    cancellationToken
                )
            ?? throw new AccessDeniedException();
        if (change.IsGranted && !target.IsActive)
            throw new AccessValidationException("New permissions require an active membership.");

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

    private async Task<MembershipRow> RequireAdministrator(
        AccessDbContext db,
        CancellationToken cancellationToken
    )
    {
        var member = await authorization.RequireMemberAsync(db, false, cancellationToken);
        return member.CanManageBusinessGrants ? member : throw new AccessDeniedException();
    }

    private static BusinessPermissionGrant Summary(BusinessGrantRow grant) =>
        new(grant.UserId, grant.Permission, grant.IsGranted, grant.Version);
}
