using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Roadmaps;

/// <summary>Projects one already-authorized roadmap's objectives; entry points retain admission ownership.</summary>
internal static class RoadmapQueries
{
    internal static async Task<PagedResult<RoadmapObjectiveSummary>> ObjectivesAsync(
        GrowthDbContext db,
        Guid roadmapId,
        PageRequest page,
        string? skillSlug,
        RoadmapObjectiveState? state,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        if (state.HasValue && !Enum.IsDefined(state.Value))
            throw new GrowthValidationException("collection.state.invalid");
        if (skillSlug?.Length > 100)
            throw new GrowthValidationException("growth.roadmap.reference-invalid");
        var query = db.RoadmapObjectives.AsNoTracking().Where(x => x.RoadmapId == roadmapId);
        if (!string.IsNullOrEmpty(skillSlug))
            query = query.Where(x => x.Content.Requirements.Any(r => r.SkillSlug == skillSlug));
        if (state.HasValue)
            query = query.Where(x => x.State == state.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Content.DueOn)
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new RoadmapObjectiveSummary(
                x.Slug,
                x.Version,
                x.Content.Title,
                x.State,
                x.Content.DueOn
            ))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, total);
    }
}
