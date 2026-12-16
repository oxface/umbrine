using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Availability;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed partial class OrganizationAccess(
    IDbContextFactory<AccessDbContext> contexts,
    IActorContextAccessor actors,
    AccessAuthorization authorization,
    IOptions<AccessWriteLimits> limits,
    IOptions<WorkingCalendarLimits> calendarLimits,
    TimeProvider clock
) : IOrganizationAccess
{
    public async Task<IReadOnlyList<OrganizationSummary>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        var user = authorization.UserId;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var suspended = db.SuspendedOrganizations();
        return await (
            from membership in db.Memberships.AsNoTracking().ActiveAt(clock.GetUtcNow())
            join organization in db.Organizations.AsNoTracking()
                on membership.OrganizationId equals organization.Id
            where membership.UserId == user && !suspended.Contains(organization.Id)
            orderby organization.Name, organization.Id
            select new OrganizationSummary(
                organization.Id,
                organization.Name,
                organization.Slug,
                organization.Version,
                membership.CanAdminister,
                membership.CanManageBusinessGrants,
                organization.IsDemo
            )
        ).ToArrayAsync(cancellationToken);
    }

    public Task<OrganizationSummary> CreateAsync(
        string name,
        CancellationToken cancellationToken
    ) => CreateOrganizationAsync(name, isDemo: false, cancellationToken);

    public Task<OrganizationSummary> CreateDemoAsync(
        string name,
        CancellationToken cancellationToken
    ) => CreateOrganizationAsync(name, isDemo: true, cancellationToken);

    private async Task<OrganizationSummary> CreateOrganizationAsync(
        string name,
        bool isDemo,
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
                IsDemo = isDemo,
            };
            if (isDemo)
                organization.SeedDemoCalendar(clock.GetUtcNow().Year);

            var membership = MembershipRow.FoundingAdministrator(
                organization.Id,
                user,
                clock.GetUtcNow()
            );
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
            await DailyWriteAllowance.ConsumeAsync(
                db,
                limits.Value,
                DailyWriteKind.OrganizationChange,
                user,
                clock.GetUtcNow(),
                cancellationToken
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

        var suspended = db.SuspendedOrganizations();
        var organizations = db
            .Organizations.AsNoTracking()
            .Where(x =>
                db.OrganizationAddresses.Any(a => a.Slug == slug && a.OrganizationId == x.Id)
                && !suspended.Contains(x.Id)
            );

        return await (
            from organization in organizations
            join membership in db.Memberships.AsNoTracking().ActiveAt(clock.GetUtcNow())
                on organization.Id equals membership.OrganizationId
            where membership.UserId == user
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
        var member = await authorization.RequireAdministratorAsync(db, cancellationToken);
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
        await DailyWriteAllowance.ConsumeAsync(
            db,
            limits.Value,
            DailyWriteKind.OrganizationChange,
            member.UserId,
            clock.GetUtcNow(),
            cancellationToken
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Summary(organization, member);
    }

    public async Task<OrganizationSummary> GetAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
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
        var member = await authorization.RequireAdministratorAsync(db, cancellationToken);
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
        await DailyWriteAllowance.ConsumeAsync(
            db,
            limits.Value,
            DailyWriteKind.OrganizationChange,
            member.UserId,
            clock.GetUtcNow(),
            cancellationToken
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Summary(organization, member);
    }

    public async Task<IReadOnlyList<OrganizationHistoryEntry>> GetHistoryAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireAdministratorAsync(db, cancellationToken);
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
            member.CanManageBusinessGrants,
            organization.IsDemo
        );

    private static string ValidName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            throw new AccessValidationException("organization.name.invalid");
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
