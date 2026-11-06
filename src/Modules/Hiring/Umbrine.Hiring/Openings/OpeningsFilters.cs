using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Openings;

internal static class OpeningsFilters
{
    internal static IQueryable<Opening> Apply(IQueryable<Opening> query, string? search)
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
            query = query.Where(x =>
                EF.Functions.ILike(x.Name, pattern, "\\")
                || EF.Functions.ILike(x.Code, pattern, "\\")
            );
        }

        return query;
    }
}
