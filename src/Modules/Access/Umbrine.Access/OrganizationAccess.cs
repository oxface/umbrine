using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class OrganizationAccess(
    IDbContextFactory<AccessDbContext> contexts,
    IActorContextAccessor actors,
    AccessAuthorization authorization,
    TimeProvider clock
) : IOrganizationAccess
{
    public async Task<IReadOnlyList<OrganizationSummary>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        var user = authorization.UserId;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await (
            from membership in db.Memberships.AsNoTracking()
            join organization in db.Organizations.AsNoTracking()
                on membership.OrganizationId equals organization.Id
            where membership.UserId == user && membership.IsActive
            orderby organization.Name, organization.Id
            select new OrganizationSummary(
                organization.Id,
                organization.Name,
                organization.Slug,
                organization.Version,
                membership.CanAdminister,
                membership.CanManageBusinessGrants
            )
        ).ToArrayAsync(cancellationToken);
    }

    public async Task<OrganizationSummary> CreateAsync(
        string name,
        CancellationToken cancellationToken
    )
    {
        var user = authorization.UserId;
        name = ValidName(name);
        var baseSlug = OrganizationSlug.FromName(name);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await using var db = await contexts.CreateDbContextAsync(cancellationToken);
            await using var transaction = await db.Database.BeginTransactionAsync(
                cancellationToken
            );
            var organization = new OrganizationRow
            {
                Id = Guid.CreateVersion7(),
                Name = name,
                Slug = attempt == 0 ? baseSlug : OrganizationSlug.WithSuffix(baseSlug),
            };
            var membership = new MembershipRow
            {
                OrganizationId = organization.Id,
                UserId = user,
                CanAdminister = true,
                CanManageBusinessGrants = true,
            };
            db.Organizations.Add(organization);
            db.OrganizationAddresses.Add(
                new OrganizationAddressRow
                {
                    Slug = organization.Slug,
                    OrganizationId = organization.Id,
                }
            );
            db.Memberships.Add(membership);
            AccessAudit.Stage(
                db,
                actors.Current,
                clock,
                organization.Id,
                organization.Id,
                new OrganizationCreatedV1(1, name, organization.Slug)
            );
            AccessAudit.Stage(
                db,
                actors.Current,
                clock,
                user,
                organization.Id,
                new MembershipCreatedV1(
                    1,
                    user,
                    membership.IsActive,
                    membership.CanAdminister,
                    membership.CanManageBusinessGrants
                )
            );
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return Summary(organization, membership);
            }
            catch (DbUpdateException error) when (IsSlugConflict(error))
            {
                // A fresh context/transaction on the next attempt avoids reusing an aborted PostgreSQL transaction.
            }
        }

        throw new OrganizationSlugUnavailableException();
    }

    public async Task<OrganizationAdmission?> ResolveAdmissionAsync(
        string address,
        CancellationToken cancellationToken
    )
    {
        var user = authorization.UserId;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var slug = OrganizationSlug.TryNormalize(address);
        if (slug is null)
            return null;

        var organizations = db
            .Organizations.AsNoTracking()
            .Where(x =>
                db.OrganizationAddresses.Any(a => a.Slug == slug && a.OrganizationId == x.Id)
            );

        return await (
            from organization in organizations
            join membership in db.Memberships.AsNoTracking()
                on organization.Id equals membership.OrganizationId
            where membership.UserId == user && membership.IsActive
            select new OrganizationAdmission(organization.Id, organization.Slug)
        ).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<OrganizationSummary> ChangeSlugAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, true, cancellationToken);
        slug = OrganizationSlug.Normalize(slug);
        var organization = await db.Organizations.SingleAsync(
            x => x.Id == member.OrganizationId,
            cancellationToken
        );
        if (organization.Version != expectedVersion)
            throw new AccessConflictException();
        if (organization.Slug == slug)
            return Summary(organization, member);

        var claimed = await db.OrganizationAddresses.SingleOrDefaultAsync(
            x => x.Slug == slug,
            cancellationToken
        );
        if (claimed is not null && claimed.OrganizationId != organization.Id)
            throw new OrganizationSlugUnavailableException();
        if (claimed is null)
            db.OrganizationAddresses.Add(
                new OrganizationAddressRow { Slug = slug, OrganizationId = organization.Id }
            );

        var previous = organization.Slug;
        organization.Slug = slug;
        organization.Version++;
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            organization.Id,
            organization.Id,
            new OrganizationSlugChangedV1(organization.Version, slug, previous)
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Summary(organization, member);
    }

    public async Task<OrganizationSummary> GetAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, false, cancellationToken);
        var organization = await db
            .Organizations.AsNoTracking()
            .SingleAsync(x => x.Id == member.OrganizationId, cancellationToken);
        return Summary(organization, member);
    }

    public async Task<OrganizationSummary> RenameAsync(
        string name,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, true, cancellationToken);
        name = ValidName(name);
        var organization = await db.Organizations.SingleAsync(
            x => x.Id == member.OrganizationId,
            cancellationToken
        );
        if (organization.Version != expectedVersion)
            throw new AccessConflictException();
        if (organization.Name == name)
            return Summary(organization, member);
        organization.Name = name;
        organization.Version++;
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            organization.Id,
            organization.Id,
            new OrganizationRenamedV1(organization.Version, name)
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Summary(organization, member);
    }

    public async Task<IReadOnlyList<MembershipSummary>> ListMembersAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, true, cancellationToken);
        return await (
            from membership in db.Memberships.AsNoTracking()
            join user in db.Accounts.AsNoTracking() on membership.UserId equals user.Id
            where membership.OrganizationId == member.OrganizationId
            orderby user.DisplayName, user.Id
            select new MembershipSummary(
                user.Id,
                user.DisplayName,
                membership.IsActive,
                membership.CanAdminister,
                membership.CanManageBusinessGrants,
                membership.Version
            )
        ).ToArrayAsync(cancellationToken);
    }

    public async Task SuspendMembershipAsync(
        Guid userId,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await authorization.RequireMemberAsync(db, true, cancellationToken);
        var member =
            await db.Memberships.SingleOrDefaultAsync(
                x => x.OrganizationId == administrator.OrganizationId && x.UserId == userId,
                cancellationToken
            ) ?? throw new AccessDeniedException();
        if (member.Version != expectedVersion)
            throw new AccessConflictException();
        if (!member.IsActive)
            return;
        member.IsActive = false;
        member.Version++;
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            userId,
            administrator.OrganizationId,
            new MembershipSuspendedV1(
                member.Version,
                userId,
                member.IsActive,
                member.CanAdminister,
                member.CanManageBusinessGrants
            )
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationHistoryEntry>> GetHistoryAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, true, cancellationToken);
        var tenant = member.OrganizationId.ToString("D");
        var rows = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Take(100)
            .ToArrayAsync(cancellationToken);
        return rows.Select(x => new OrganizationHistoryEntry(
                x.Id,
                x.OccurredAt,
                x.ActorKey!,
                x.Action,
                x.SchemaVersion,
                AccessAudit.Read(x)
            ))
            .ToArray();
    }

    private static OrganizationSummary Summary(
        OrganizationRow organization,
        MembershipRow member
    ) =>
        new(
            organization.Id,
            organization.Name,
            organization.Slug,
            organization.Version,
            member.CanAdminister,
            member.CanManageBusinessGrants
        );

    private static string ValidName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            throw new AccessValidationException("Enter an organization name of 1–200 characters.");
        return name.Trim();
    }

    private static bool IsSlugConflict(DbUpdateException error) =>
        error.InnerException
            is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "pk_organization_addresses" or "ux_organizations_slug",
            };

    private static async Task SaveAsync(AccessDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (IsSlugConflict(error))
        {
            throw new OrganizationSlugUnavailableException();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AccessConflictException();
        }
    }
}
