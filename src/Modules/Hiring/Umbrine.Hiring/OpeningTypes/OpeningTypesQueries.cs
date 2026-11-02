using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.OpeningTypes;

internal sealed class OpeningTypeListItem
{
    public Guid Id { get; init; }
    public string Slug { get; init; } = "";
    public string Name { get; init; } = "";
    public bool HasDraft { get; init; }
    public int? PublishedRevision { get; init; }
}

internal static class OpeningTypesQueries
{
    internal static Task<DateTimeOffset?> LastChangeTimeAsync(
        HiringDbContext db,
        Guid typeId,
        CancellationToken cancellationToken
    )
    {
        var key = typeId.ToString("D");
        return db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectKey == key && x.SubjectType == "opening-type")
            .MaxAsync(x => (DateTimeOffset?)x.OccurredAt, cancellationToken);
    }

    internal static IQueryable<OpeningTypeListItem> Current(HiringDbContext db) =>
        from type in db.OpeningTypes.AsNoTracking()
        join revision in db.OpeningTypeRevisions.AsNoTracking()
            on new
            {
                OpeningTypeId = type.Id,
                Number = type.DraftNumber ?? type.PublishedNumber,
            } equals new { revision.OpeningTypeId, Number = (int?)revision.Number }
        select new OpeningTypeListItem
        {
            Id = type.Id,
            Slug = type.Slug,
            Name = revision.Name,
            HasDraft = type.DraftNumber != null,
            PublishedRevision = type.PublishedNumber,
        };
}
