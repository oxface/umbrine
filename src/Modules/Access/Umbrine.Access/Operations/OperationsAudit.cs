using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;

namespace Umbrine.Access.Operations;

internal static class OperationsAudit
{
    internal static ActorContext StaffActor(WorkforceOperator staff) =>
        new(
            Actor.Human(
                new ActorId(JsonSerializer.Serialize(new[] { staff.Issuer, staff.Subject }))
            )
        );

    internal static void Stage<T>(
        OrganizationOperationsDbContext db,
        DateTimeOffset occurredAt,
        ActorContext actor,
        Guid organizationId,
        Guid subjectId,
        string action,
        T details
    ) =>
        new EfAudit<OrganizationOperationsDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(occurredAt),
                occurredAt,
                actor,
                "access",
                action,
                "operator",
                subjectId.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(details),
                tenantKey: organizationId.ToString("D")
            )
        );

    internal static async Task<PagedResult<T>> ListAsync<T>(
        OrganizationOperationsDbContext db,
        Guid organizationId,
        string action,
        PageRequest page,
        Func<AuditRecord, T> project,
        CancellationToken cancellationToken
    )
    {
        var scope = organizationId.ToString("D");
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(row => row.TenantKey == scope && row.Action == action);
        var rows = await query
            .OrderByDescending(row => row.OccurredAt)
            .ThenByDescending(row => row.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(project).ToArray(),
            page.PageIndex,
            page.PageSize,
            await query.CountAsync(cancellationToken)
        );
    }
}
