using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

internal sealed partial class InterviewContentService
{
    public async Task<PagedResult<InterviewContentCriterionSummary>> ListCriteriaAsync(
        PageRequest page,
        string? search,
        string? state,
        string? sort,
        bool descending,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        var selected = await criteria.ListAsync(
            page,
            search,
            state,
            sort,
            descending,
            cancellationToken
        );
        var slugs = selected.Items.Select(x => x.Slug).ToArray();
        var counts = await InterviewContentQueries
            .CountByCriterion(db, authorization.CurrentUserId, slugs)
            .ToDictionaryAsync(x => x.Slug, cancellationToken);
        return new(
            selected
                .Items.Select(x => new InterviewContentCriterionSummary(
                    x.Slug,
                    x.Name,
                    x.HasDraft,
                    x.PublishedRevision,
                    counts[x.Slug].Questions,
                    counts[x.Slug].Exercises
                ))
                .ToArray(),
            selected.PageIndex,
            selected.PageSize,
            selected.TotalCount
        );
    }
}
