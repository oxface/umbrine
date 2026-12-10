using System.Collections.Frozen;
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

    internal Task<PagedResult<CandidateHistoryEntry>> ReadAsync(
        string subjectType,
        Guid id,
        PageRequest page,
        CancellationToken cancellationToken
    ) => ReadAsync(subjectType, id, page, FrozenSet<string>.Empty, cancellationToken);

    /// <summary>Reads one authorized subject's history page, newest first.</summary>
    /// <remarks>Callers authorize the subject before reading. Entries whose action is in
    /// <paramref name="withheldActions"/> keep their event, actor and time but carry no details; callers pass
    /// the actions whose snapshots are guarded by permissions the current viewer lacks. Stored audit is unchanged.</remarks>
    internal async Task<PagedResult<CandidateHistoryEntry>> ReadAsync(
        string subjectType,
        Guid id,
        PageRequest page,
        IReadOnlySet<string> withheldActions,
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
                    withheldActions.Contains(x.Action) ? null : x.Details
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }
}
