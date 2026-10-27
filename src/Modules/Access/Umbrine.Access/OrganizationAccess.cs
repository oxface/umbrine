using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class OrganizationAccess(
    IDbContextFactory<AccessDbContext> contexts,
    IActorContextAccessor actors,
    ITenantContextAccessor tenants,
    TimeProvider clock
) : IOrganizationAccess
{
    private Guid UserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParseExact(actor.Id!.Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();
    private Guid OrganizationId =>
        Guid.TryParseExact(tenants.Current.RequireTenant().Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();

    public async Task<IReadOnlyList<OrganizationSummary>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        var user = UserId;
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
        var user = UserId;
        name = ValidName(name);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var organization = new OrganizationRow { Id = Guid.CreateVersion7(), Name = name };
        var membership = new MembershipRow
        {
            OrganizationId = organization.Id,
            UserId = user,
            CanAdminister = true,
            CanManageBusinessGrants = true,
        };
        db.Organizations.Add(organization);
        db.Memberships.Add(membership);
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            "organization.created",
            organization.Id,
            organization.Id,
            1,
            name
        );
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            "membership.created",
            user,
            organization.Id,
            1,
            memberUserId: user,
            isActive: membership.IsActive,
            canAdminister: membership.CanAdminister,
            canManageBusinessGrants: membership.CanManageBusinessGrants
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Summary(organization, membership);
    }

    public async Task<bool> CanEnterAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var user = UserId;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db
            .Memberships.AsNoTracking()
            .AnyAsync(
                x => x.OrganizationId == organizationId && x.UserId == user && x.IsActive,
                cancellationToken
            );
    }

    public async Task<OrganizationSummary> GetAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await RequireMemberAsync(db, false, cancellationToken);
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
        var member = await RequireMemberAsync(db, true, cancellationToken);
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
            "organization.renamed",
            organization.Id,
            organization.Id,
            organization.Version,
            name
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
        var member = await RequireMemberAsync(db, true, cancellationToken);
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
        var administrator = await RequireMemberAsync(db, true, cancellationToken);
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
            "membership.suspended",
            userId,
            administrator.OrganizationId,
            member.Version,
            memberUserId: userId,
            isActive: member.IsActive,
            canAdminister: member.CanAdminister,
            canManageBusinessGrants: member.CanManageBusinessGrants
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationHistoryEntry>> GetHistoryAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await RequireMemberAsync(db, true, cancellationToken);
        var tenant = member.OrganizationId.ToString("D");
        var rows = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Take(100)
            .ToArrayAsync(cancellationToken);
        return rows.Select(x =>
            {
                var details = x.Details.Deserialize<AccessAudit.HistoryDetailsV1>()!;
                return new OrganizationHistoryEntry(
                    x.Id,
                    x.OccurredAt,
                    x.ActorKey!,
                    x.Action,
                    details.Version,
                    details.Name,
                    details.MemberUserId,
                    details.IsActive,
                    details.CanAdminister,
                    details.CanManageBusinessGrants
                );
            })
            .ToArray();
    }

    private async Task<MembershipRow> RequireMemberAsync(
        AccessDbContext db,
        bool administrator,
        CancellationToken cancellationToken
    )
    {
        var tenant = OrganizationId;
        var user = UserId;
        var member = await db
            .Memberships.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.OrganizationId == tenant && x.UserId == user && x.IsActive,
                cancellationToken
            );
        return member is not null && (!administrator || member.CanAdminister)
            ? member
            : throw new AccessDeniedException();
    }

    private static OrganizationSummary Summary(
        OrganizationRow organization,
        MembershipRow member
    ) =>
        new(
            organization.Id,
            organization.Name,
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

    private static async Task SaveAsync(AccessDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AccessConflictException();
        }
    }
}
