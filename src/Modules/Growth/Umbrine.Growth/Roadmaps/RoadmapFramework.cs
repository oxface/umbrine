using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Framework;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.Roadmaps;

internal sealed class RoadmapFramework(GrowthDbContext db, RoadmapAuthorization authorization)
    : IMyRoadmapFramework
{
    public async Task<IReadOnlyList<int>> SkillRevisionsAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await authorization.RequireSelfAsync(cancellationToken);
        var numbers = await (
            from skill in db.Skills.AsNoTracking()
            join revision in db.SkillRevisions.AsNoTracking().IgnoreAutoIncludes()
                on skill.Id equals revision.SkillId
            where skill.Slug == slug && revision.IsPublished
            orderby revision.Number descending
            select revision.Number
        ).ToArrayAsync(cancellationToken);
        if (numbers.Length == 0)
            throw new GrowthValidationException("growth.roadmap.reference-invalid");

        return numbers;
    }

    public async Task<PagedResult<RoadmapDefinitionOption>> SkillsAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await authorization.RequireSelfAsync(cancellationToken);
        var offset = page.Offset;
        var query =
            from skill in db.Skills.AsNoTracking().Where(x => !x.IsArchived)
            join revision in db.SkillRevisions.AsNoTracking().IgnoreAutoIncludes()
                on new { SkillId = skill.Id, Number = skill.PublishedNumber } equals new
                {
                    revision.SkillId,
                    Number = (int?)revision.Number,
                }
            select new
            {
                skill.Slug,
                revision.Name,
                Revision = revision.Number,
            };
        if (SearchPattern(search) is { } pattern)
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern, "\\"));
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Slug)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new RoadmapDefinitionOption(x.Slug, x.Name, x.Revision))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, total);
    }

    public async Task<PagedResult<RoadmapDefinitionOption>> ProfilesAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await authorization.RequireSelfAsync(cancellationToken);
        var offset = page.Offset;
        var query =
            from profile in db.Profiles.AsNoTracking()
            join revision in db.ProfileRevisions.AsNoTracking().IgnoreAutoIncludes()
                on new { ProfileId = profile.Id, Number = profile.PublishedNumber } equals new
                {
                    revision.ProfileId,
                    Number = (int?)revision.Number,
                }
            select new
            {
                profile.Slug,
                revision.Name,
                Revision = revision.Number,
            };
        if (SearchPattern(search) is { } pattern)
            query = query.Where(x => EF.Functions.ILike(x.Name, pattern, "\\"));
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Slug)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new RoadmapDefinitionOption(x.Slug, x.Name, x.Revision))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, total);
    }

    public async Task<SkillRevision> SkillAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        await authorization.RequireSelfAsync(cancellationToken);
        return await RequireSkillAsync(slug, revision, cancellationToken);
    }

    public async Task<TargetProfileRevision> ProfileAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        await authorization.RequireSelfAsync(cancellationToken);
        return await RequireProfileAsync(slug, revision, cancellationToken);
    }

    /// <summary>Resolves published, tenant-scoped content after the owning operation has admitted its caller.</summary>
    internal async Task<SkillRevision> RequireSkillAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        var id = await db
            .Skills.AsNoTracking()
            .Where(x => x.Slug == slug)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken);
        var row = await db
            .SkillRevisions.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.SkillId == id && x.Number == revision && x.IsPublished,
                cancellationToken
            )
            ?? throw new GrowthValidationException("growth.roadmap.reference-invalid");
        return row.ToDetail();
    }

    /// <summary>Resolves a published profile without exposing draft expectations; the caller owns admission.</summary>
    internal async Task<TargetProfileRevision> RequireProfileAsync(
        string slug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        var id = await db
            .Profiles.AsNoTracking()
            .Where(x => x.Slug == slug)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken);
        var row = await db
            .ProfileRevisions.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.ProfileId == id && x.Number == revision && x.IsPublished,
                cancellationToken
            )
            ?? throw new GrowthValidationException("growth.roadmap.reference-invalid");
        return (await ProfileRequirementLabels.ResolveAsync(db, [row], cancellationToken))[
            row.Number
        ];
    }

    /// <summary>Validates explicit references in the admitted operation without inferring coverage or adopting newer revisions.</summary>
    internal async Task ValidateRequirementsAsync(
        IEnumerable<ObjectiveRequirement> requirements,
        CancellationToken cancellationToken
    )
    {
        foreach (var group in requirements.GroupBy(x => (x.SkillSlug, x.Revision)))
        {
            var skill = await RequireSkillAsync(
                group.Key.SkillSlug,
                group.Key.Revision,
                cancellationToken
            );
            foreach (var reference in group)
            {
                var level = skill.Content.Levels.SingleOrDefault(x => x.Key == reference.LevelKey);
                if (
                    level is null
                    || (
                        reference.PointKey is not null
                        && !level.Points.Any(x => x.Key == reference.PointKey)
                    )
                )
                    throw new GrowthValidationException("growth.roadmap.reference-invalid");
            }
        }
    }

    private static string? SearchPattern(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return null;
        if (search.Length > 200)
            throw new GrowthValidationException("collection.search.too-long");
        return "%"
            + search
                .Trim()
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal)
            + "%";
    }
}
