using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Candidates;

internal sealed class CandidateAudit(
    HiringDbContext db,
    IActorContextAccessor actors,
    TimeProvider clock
)
{
    internal void Stage(string subjectType, Guid id, string action, object snapshot)
    {
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                action,
                subjectType,
                id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(snapshot),
                tenantKey: db.RequiredOrganizationKey
            )
        );
    }

    internal async Task<PagedResult<CandidateHistoryEntry>> ReadAsync(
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
            rows.Select(x => new CandidateHistoryEntry(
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
