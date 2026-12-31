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

    /// <summary>Checks whether an admitted roadmap's saved history refers to the exact skill revision.</summary>
    internal Task<bool> HasRoadmapBaselineAsync(
        Guid[] roadmapIds,
        string skillSlug,
        int revision,
        CancellationToken cancellationToken
    ) =>
        HasRetainedReferenceAsync(
            "roadmap",
            roadmapIds,
            new { Baselines = new[] { new { SkillSlug = skillSlug, Revision = revision } } },
            cancellationToken
        );

    /// <summary>Checks whether an admitted objective's saved history refers to the exact skill revision.</summary>
    internal Task<bool> HasObjectiveRequirementAsync(
        Guid[] objectiveIds,
        string skillSlug,
        int revision,
        CancellationToken cancellationToken
    ) =>
        HasRetainedReferenceAsync(
            "roadmap-objective",
            objectiveIds,
            new { Requirements = new[] { new { SkillSlug = skillSlug, Revision = revision } } },
            cancellationToken
        );

    /// <summary>Reads distinct profile references, without transferring the admitted roadmaps' audit snapshots.</summary>
    internal async Task<RoadmapProfileReference[]> ReadRetainedProfilesAsync(
        Guid[] roadmapIds,
        CancellationToken cancellationToken
    )
    {
        var references = await RetainedSnapshots("roadmap", roadmapIds)
            .Select(row =>
                row.Details.GetProperty("Snapshot")
                    .GetProperty(nameof(RoadmapDetail.Content))
                    .GetProperty(nameof(RoadmapPlan.TargetProfile))
            )
            .Select(profile => new
            {
                Slug = profile.GetProperty(nameof(RoadmapProfileReference.Slug)).GetString(),
                Revision = (int?)
                    profile.GetProperty(nameof(RoadmapProfileReference.Revision)).GetInt32(),
            })
            .Where(profile => profile.Slug != null && profile.Revision != null)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        return references
            .Select(profile => new RoadmapProfileReference(profile.Slug!, profile.Revision!.Value))
            .ToArray();
    }

    private Task<bool> HasRetainedReferenceAsync(
        string subject,
        Guid[] ids,
        object content,
        CancellationToken cancellationToken
    )
    {
        var match = JsonSerializer.SerializeToElement(new { Snapshot = new { Content = content } });
        return RetainedSnapshots(subject, ids)
            .AnyAsync(row => EF.Functions.JsonContains(row.Details, match), cancellationToken);
    }

    private IQueryable<AuditRecord> RetainedSnapshots(string subject, Guid[] ids)
    {
        var keys = ids.Select(id => id.ToString("D")).ToArray();
        return db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(row => row.SubjectType == subject && keys.Contains(row.SubjectKey));
    }

    /// <summary>Pages attributable change summaries without reading or evaluating any retained snapshot.</summary>
    /// <remarks>The caller must admit the subject first. Only scalar audit columns are selected, so
    /// PostgreSQL never detoasts the <c>details</c> payloads while counting or paging.</remarks>
    internal async Task<PagedResult<GrowthHistorySummary>> SummariesAsync(
        string subjectType,
        Guid id,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var query = Subject(subjectType, id);
        var count = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new GrowthHistorySummary(
                x.Id,
                x.OccurredAt,
                x.ActorKey!,
                x.Action,
                x.SchemaVersion
            ))
            .ToArrayAsync(cancellationToken);

        return new(items, page.PageIndex, page.PageSize, count);
    }

    /// <summary>Reads one retained snapshot only when it belongs to the already admitted subject.</summary>
    /// <exception cref="GrowthNotFoundException">The entry is absent, belongs to another subject or organization.</exception>
    internal async Task<GrowthHistoryEntry> EntryAsync(
        string subjectType,
        Guid id,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        var entry = await Subject(subjectType, id)
            .Where(x => x.Id == entryId)
            .Select(x => new GrowthHistoryEntry(
                x.Id,
                x.OccurredAt,
                x.ActorKey!,
                x.Action,
                x.SchemaVersion,
                x.Details
            ))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new GrowthNotFoundException();

        return entry;
    }

    private IQueryable<AuditRecord> Subject(string subjectType, Guid id)
    {
        var key = id.ToString("D");
        return db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectType == subjectType && x.SubjectKey == key);
    }
}
