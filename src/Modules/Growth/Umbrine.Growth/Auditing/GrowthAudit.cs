using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Auditing;

/// <summary>Stages full accepted-change snapshots in the caller's transaction; it does not flush or commit.</summary>
internal sealed class GrowthAudit(
    GrowthDbContext db,
    IActorContextAccessor actors,
    TimeProvider clock
)
{
    internal void Stage(string subjectType, Guid id, long version, string action, object snapshot)
    {
        var now = clock.GetUtcNow();
        new EfAudit<GrowthDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "growth",
                action,
                subjectType,
                id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(new { Version = version, Snapshot = snapshot }),
                tenantKey: db.RequiredOrganization.ToString("D")
            )
        );
    }

    /// <summary>Returns the latest committed time of one change action for each listed subject.</summary>
    internal async Task<Dictionary<Guid, DateTimeOffset>> LatestChangesAsync(
        string subjectType,
        string action,
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken
    )
    {
        var keys = ids.Select(id => id.ToString("D")).ToArray();
        var changes = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectType == subjectType && x.Action == action)
            .Where(x => keys.Contains(x.SubjectKey))
            .Select(x => new { x.SubjectKey, x.OccurredAt })
            .ToArrayAsync(cancellationToken);

        return changes
            .GroupBy(x => Guid.Parse(x.SubjectKey!))
            .ToDictionary(group => group.Key, group => group.Max(x => x.OccurredAt));
    }

    internal async Task<PagedResult<GrowthHistoryEntry>> HistoryAsync(
        string subjectType,
        Guid id,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var key = id.ToString("D");
        var query = db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectType == subjectType && x.SubjectKey == key);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(x => new GrowthHistoryEntry(
                    x.Id,
                    x.OccurredAt,
                    x.ActorKey!,
                    x.Action,
                    x.SchemaVersion,
                    x.Details
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }
}
