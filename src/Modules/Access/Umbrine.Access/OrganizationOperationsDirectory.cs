using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Availability;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;

namespace Umbrine.Access;

internal sealed class OrganizationOperationsDirectory(
    IDbContextFactory<OrganizationAvailabilityDbContext> contexts
) : IOrganizationOperationsDirectory
{
    public async Task<PagedResult<OperationsOrganization>> ListAsync(
        string? search,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        search = search?.Trim() ?? "";
        if (search.Length > 200)
            throw new AccessValidationException("collection.search.too-long");

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var query = db.Organizations.AsNoTracking();
        if (search.Length > 0)
        {
            var pattern =
                "%"
                + search
                    .Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal)
                + "%";
            query = query.Where(x =>
                EF.Functions.ILike(x.Name, pattern, "\\")
                || EF.Functions.ILike(x.Slug, pattern, "\\")
            );
        }

        var count = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new OperationsOrganization(
                x.Id,
                x.Name,
                x.Slug,
                !db.Availability.Any(state => state.OrganizationId == x.Id && !state.IsActive),
                x.IsDemo
            ))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, count);
    }

    public async Task<OperationsOrganization?> FindAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db
            .Organizations.AsNoTracking()
            .Where(x => x.Slug == slug)
            .Select(x => new OperationsOrganization(
                x.Id,
                x.Name,
                x.Slug,
                !db.Availability.Any(state => state.OrganizationId == x.Id && !state.IsActive),
                x.IsDemo
            ))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
