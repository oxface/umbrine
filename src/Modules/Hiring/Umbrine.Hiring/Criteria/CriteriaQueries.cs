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
