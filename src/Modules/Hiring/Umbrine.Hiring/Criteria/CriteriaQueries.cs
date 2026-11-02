using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Criteria;

internal sealed class CriterionListItem
{
    public Guid Id { get; init; }
    public string Slug { get; init; } = "";
    public string Name { get; init; } = "";
    public bool HasDraft { get; init; }
    public int? PublishedRevision { get; init; }
}

internal static class CriteriaQueries
{
    internal static Task<DateTimeOffset?> LastChangeTimeAsync(
        HiringDbContext db,
        Guid criterionId,
        CancellationToken cancellationToken
    )
    {
        var key = criterionId.ToString("D");
        return db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectKey == key && x.SubjectType == "criterion")
            .MaxAsync(x => (DateTimeOffset?)x.OccurredAt, cancellationToken);
    }

    // Publication time comes from the existing transactional audit, not a draft save timestamp.
    internal static async Task<IReadOnlyDictionary<int, DateTimeOffset>> PublicationTimesAsync(
        HiringDbContext db,
        Guid criterionId,
        CancellationToken cancellationToken
    )
    {
        var key = criterionId.ToString("D");
        var events = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x =>
                x.SubjectKey == key && x.Action == "criterion.published" && x.SchemaVersion == 1
            )
            .Select(x => new { x.OccurredAt, x.Details })
            .ToArrayAsync(cancellationToken);
        return events.ToDictionary(
            x => x.Details.GetProperty("Revision").GetProperty("Number").GetInt32(),
            x => x.OccurredAt
        );
    }

    internal static IQueryable<CriterionListItem> Current(HiringDbContext db) =>
        from criterion in db.Criteria.AsNoTracking()
        join revision in db.Revisions.AsNoTracking()
            on new
            {
                CriterionId = criterion.Id,
                Number = criterion.DraftNumber ?? criterion.PublishedNumber,
            } equals new { revision.CriterionId, Number = (int?)revision.Number }
        select new CriterionListItem
        {
            Id = criterion.Id,
            Slug = criterion.Slug,
            Name = revision.Name,
            HasDraft = criterion.DraftNumber != null,
            PublishedRevision = criterion.PublishedNumber,
        };
}
