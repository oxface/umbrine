using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.AssessmentHistory;

internal sealed partial class HistoricalBaselines
{
    public async Task<PagedResult<HistoricalBaselineRubric>> RubricsAsync(
        Guid id,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await GetAsync(id, cancellationToken);
        var pattern = string.IsNullOrWhiteSpace(search)
            ? null
            : "%"
                + search
                    .Trim()
                    .Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal)
                + "%";
        if (search?.Length > 200)
            throw new GrowthValidationException("collection.search.too-long");

        var query =
            from skill in db.Skills.AsNoTracking()
            join revision in db.SkillRevisions.AsNoTracking()
                on new { SkillId = skill.Id, Number = skill.PublishedNumber } equals new
                {
                    revision.SkillId,
                    Number = (int?)revision.Number,
                }
            where
                !skill.IsArchived
                && revision.IsPublished
                && (pattern == null || EF.Functions.ILike(revision.Name, pattern, "\\"))
            select new
            {
                skill.Slug,
                revision.Name,
                revision.Number,
                revision.SkillId,
            };
        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Slug)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(x => new HistoricalBaselineRubric(
                x.Slug,
                x.Name,
                x.Number,
                db.SkillLevels.Where(level =>
                        level.SkillId == x.SkillId && level.Revision == x.Number
                    )
                    .OrderBy(level => level.Position)
                    .Select(level => new HistoricalBaselineRubricLevel(
                        level.Key,
                        level.Label,
                        level.Description
                    ))
                    .ToArray()
            ))
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, total);
    }

    private async Task<HistoricalBaselineRubric?> ReadRubricAsync(
        string slug,
        int number,
        CancellationToken cancellationToken
    ) =>
        await (
            from skill in db.Skills.AsNoTracking()
            join revision in db.SkillRevisions.AsNoTracking() on skill.Id equals revision.SkillId
            where
                skill.Slug == slug
                && !skill.IsArchived
                && revision.Number == number
                && revision.IsPublished
            select new HistoricalBaselineRubric(
                skill.Slug,
                revision.Name,
                revision.Number,
                db.SkillLevels.Where(level =>
                        level.SkillId == revision.SkillId && level.Revision == revision.Number
                    )
                    .OrderBy(level => level.Position)
                    .Select(level => new HistoricalBaselineRubricLevel(
                        level.Key,
                        level.Label,
                        level.Description
                    ))
                    .ToArray()
            )
        ).SingleOrDefaultAsync(cancellationToken);
}
