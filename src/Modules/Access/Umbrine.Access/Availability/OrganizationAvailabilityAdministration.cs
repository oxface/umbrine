using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;

namespace Umbrine.Access.Availability;

internal sealed class OrganizationAvailabilityAdministration(
    IDbContextFactory<OrganizationAvailabilityDbContext> contexts,
    TimeProvider clock
) : IOrganizationAvailabilityAdministration
{
    private const string Action = "organization.availability-changed";
    private const string Module = "access";
    private const string SubjectType = "organization-availability";

    public async Task<OrganizationAvailabilityState> GetAsync(
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var availability = await db
            .Availability.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OrganizationId == organizationId, cancellationToken);
        return availability?.State ?? new(true, 0);
    }

    public async Task<OrganizationAvailabilityState> ChangeAsync(
        Guid organizationId,
        ChangeOrganizationAvailability change,
        OrganizationAvailabilityOperator staff,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Order the first change and later revisions by immutable organization ID.
        var key = $"access:organization-availability:{organizationId:D}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );

        var current = await db.Availability.SingleOrDefaultAsync(
            x => x.OrganizationId == organizationId,
            cancellationToken
        );
        var availability = current ?? OrganizationAvailability.For(organizationId);
        var before = availability.State;
        if (!availability.Change(change))
            return before;

        if (current is null)
            db.Availability.Add(availability);

        var after = availability.State;
        var details = new OrganizationAvailabilityChangedV1(
            staff.DisplayName,
            staff.Issuer,
            staff.Subject,
            change.Reason.Trim(),
            before,
            after
        );
        var actorKey = JsonSerializer.Serialize(new[] { staff.Issuer, staff.Subject });
        var tenantKey = organizationId.ToString("D");
        var now = clock.GetUtcNow();
        new EfAudit<OrganizationAvailabilityDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                new ActorContext(Actor.Human(new ActorId(actorKey))),
                Module,
                Action,
                SubjectType,
                tenantKey,
                "accepted",
                1,
                JsonSerializer.SerializeToElement(details),
                tenantKey: tenantKey
            )
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return after;
    }

    public async Task<PagedResult<OrganizationAvailabilityHistoryEntry>> HistoryAsync(
        Guid organizationId,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var scope = organizationId.ToString("D");
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x =>
                x.SubjectType == SubjectType && x.SubjectKey == scope && x.TenantKey == scope
            );
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(x => new OrganizationAvailabilityHistoryEntry(
                    x.Id,
                    x.OccurredAt,
                    x.ActorKey!,
                    x.Action,
                    x.SchemaVersion,
                    x.Action == Action && x.SchemaVersion == 1
                        ? x.Details.Deserialize<OrganizationAvailabilityChangedV1>()
                        : null
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }
}
