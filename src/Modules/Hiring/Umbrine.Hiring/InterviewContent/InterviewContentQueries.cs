using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent;

internal sealed class InterviewContentListRow
{
    public Guid Id { get; init; }
    public string Slug { get; init; } = "";
    public string Name { get; init; } = "";
    public InterviewContentKind Kind { get; init; }
    public bool HasDraft { get; init; }
    public int? PublishedRevision { get; init; }
}

internal static class InterviewContentQueries
{
    internal static IQueryable<InterviewContentListRow> Current(HiringDbContext db) =>
        from item in db.InterviewContent.AsNoTracking()
        join revision in db.InterviewContentRevisions.AsNoTracking()
            on new
            {
                ItemId = item.Id,
                Number = item.DraftNumber ?? item.PublishedNumber,
            } equals new { revision.ItemId, Number = (int?)revision.Number }
        select new InterviewContentListRow
        {
            Id = item.Id,
            Slug = item.Slug,
            Name = revision.Name,
            Kind = revision.Content.Kind,
            HasDraft = item.DraftNumber != null,
            PublishedRevision = item.PublishedNumber,
        };
}

internal static class InterviewContentFilters
{
    internal static IQueryable<InterviewContentListRow> Apply(
        IQueryable<InterviewContentListRow> query,
        string? search,
        string? state,
        InterviewContentKind? kind
    )
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern =
                "%"
                + search
                    .Trim()
                    .Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal)
                + "%";
            query = query.Where(item => EF.Functions.ILike(item.Name, pattern));
        }

        query = state switch
        {
            null or "" => query,
            "draft" => query.Where(item => item.HasDraft),
            "published" => query.Where(item => item.PublishedRevision != null),
            _ => throw new HiringValidationException("collection.state.invalid"),
        };
        if (kind is not null)
        {
            if (!Enum.IsDefined(kind.Value))
                throw new HiringValidationException("hiring.content.invalid");
            query = query.Where(item => item.Kind == kind);
        }

        return query;
    }
}
