using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Framework;

internal sealed class JobProfileDirectory(GrowthDbContext db, IBusinessPermissions permissions)
    : IJobProfileDirectory
{
    public async Task<PagedResult<JobProfileReference>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        if (search?.Length > 200)
            throw new GrowthValidationException("collection.search.too-long");
        var query =
            from profile in db.Profiles.AsNoTracking()
            join revision in db.ProfileRevisions.AsNoTracking()
                on new { ProfileId = profile.Id, Number = profile.PublishedNumber } equals new
                {
                    revision.ProfileId,
                    Number = (int?)revision.Number,
                }
            where revision.IsPublished
            select new
            {
                profile.Slug,
                revision.Number,
                revision.Name,
            };
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern =
                "%"
                + search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")
                + "%";
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern, "\\"));
        }

        return new(
            await query
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Slug)
                .Skip(page.Offset)
                .Take(page.PageSize)
                .Select(x => new JobProfileReference(x.Slug, x.Number, x.Name))
                .ToArrayAsync(cancellationToken),
            page.PageIndex,
            page.PageSize,
            await query.CountAsync(cancellationToken)
        );
    }

    public async Task<PublishedJobProfile> GetAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        var row = await (
            from profile in db.Profiles.AsNoTracking()
            join definition in db.ProfileRevisions.AsNoTracking()
                on profile.Id equals definition.ProfileId
            where profile.Slug == slug && definition.Number == revision && definition.IsPublished
            select definition
        ).SingleOrDefaultAsync(cancellationToken) ?? throw new GrowthNotFoundException();
        var detail = (await ProfileRequirementLabels.ResolveAsync(db, [row], cancellationToken))[
            row.Number
        ];
        return new(new(slug, revision, row.Name), detail.Content, detail.Requirements);
    }
}
