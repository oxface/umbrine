using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.OpeningTypes;

internal static class OpeningTypesFilters
{
    internal static IQueryable<OpeningTypeListItem> Apply(
        IQueryable<OpeningTypeListItem> query,
        string? search,
        string? state
    )
    {
        if (search?.Length > 200)
            throw new HiringValidationException("collection.search.too-long");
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
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern, "\\"));
        }

        return state switch
        {
            null or "" => query,
            "draft" => query.Where(x => x.HasDraft),
            "published" => query.Where(x => x.PublishedRevision != null),
            _ => throw new HiringValidationException("collection.filter.invalid"),
        };
    }
}
