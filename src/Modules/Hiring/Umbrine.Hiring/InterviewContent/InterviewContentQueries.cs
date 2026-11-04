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
    public bool IsArchived { get; init; }
    public bool IsExcluded { get; init; }
    public bool HasDraft { get; init; }
    public int? PublishedRevision { get; init; }
}

internal static class InterviewContentQueries
{
    internal sealed record CriterionCounts(string Slug, int Questions, int Exercises);

    // Aggregate only the selected page in SQL. Match criterion identity across rubric revisions,
    // while counting each item's current working revision once, just like the linked collection.
    internal static IQueryable<CriterionCounts> CountByCriterion(
        HiringDbContext db,
        Guid owner,
        string[] slugs
    )
    {
        var visible =
            from item in db.InterviewContent.AsNoTracking()
            join revision in db.InterviewContentRevisions.AsNoTracking()
                on new
                {
                    ItemId = item.Id,
                    Number = item.DraftNumber ?? item.PublishedNumber,
                } equals new { revision.ItemId, Number = (int?)revision.Number }
            where
                !item.IsArchived
                && !db.InterviewContentExclusions.Any(x =>
                    x.OwnerId == owner && x.ItemId == item.Id
                )
            select revision;
        return db
            .Criteria.AsNoTracking()
            .Where(x => slugs.Contains(x.Slug))
            .Select(criterion => new CriterionCounts(
                criterion.Slug,
                visible.Count(x =>
                    x.Content.Kind == InterviewContentKind.Question
                    && EF.Property<List<InterviewCriterionReference>>(x.Content, "criteria")
                        .Any(link => link.CriterionSlug == criterion.Slug)
                ),
                visible.Count(x =>
                    x.Content.Kind == InterviewContentKind.PracticalExercise
                    && EF.Property<List<InterviewCriterionReference>>(x.Content, "criteria")
                        .Any(link => link.CriterionSlug == criterion.Slug)
                )
            ));
    }

    internal static IQueryable<InterviewContentListRow> Current(
        HiringDbContext db,
        Guid owner,
        string? criterionSlug = null
    ) =>
        from item in db.InterviewContent.AsNoTracking()
        join revision in db.InterviewContentRevisions.AsNoTracking()
            on new
            {
                ItemId = item.Id,
                Number = item.DraftNumber ?? item.PublishedNumber,
            } equals new { revision.ItemId, Number = (int?)revision.Number }
        where
            criterionSlug == null
            || EF.Property<List<InterviewCriterionReference>>(revision.Content, "criteria")
                .Any(reference => reference.CriterionSlug == criterionSlug)
        select new InterviewContentListRow
        {
            Id = item.Id,
            Slug = item.Slug,
            Name = revision.Name,
            Kind = revision.Content.Kind,
            IsArchived = item.IsArchived,
            IsExcluded = db.InterviewContentExclusions.Any(exclusion =>
                exclusion.OwnerId == owner && exclusion.ItemId == item.Id
            ),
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
            null or "" => query.Where(item => !item.IsArchived && !item.IsExcluded),
            "draft" => query.Where(item => !item.IsArchived && !item.IsExcluded && item.HasDraft),
            "published" => query.Where(item =>
                !item.IsArchived && !item.IsExcluded && item.PublishedRevision != null
            ),
            "archived" => query.Where(item => item.IsArchived),
            "excluded" => query.Where(item => item.IsExcluded),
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
