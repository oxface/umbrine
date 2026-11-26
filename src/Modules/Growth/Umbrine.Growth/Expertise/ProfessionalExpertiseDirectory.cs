using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Expertise;

internal sealed class ProfessionalExpertiseDirectory(GrowthDbContext db)
    : IProfessionalExpertiseDirectory
{
    public async Task<IReadOnlyList<ProfessionalExpertise>> SearchAsync(
        string term,
        IReadOnlyList<Guid> personIds,
        CancellationToken cancellationToken
    )
    {
        if (personIds.Count == 0)
            return [];

        var pattern =
            "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        var published = await (
            from skill in db.Skills
            join revision in db.SkillRevisions
                on new
                {
                    skill.OrganizationId,
                    SkillId = skill.Id,
                    Number = skill.PublishedNumber,
                } equals new
                {
                    revision.OrganizationId,
                    revision.SkillId,
                    Number = (int?)revision.Number,
                }
            where !skill.IsArchived && EF.Functions.ILike(revision.Name, pattern, "\\")
            select new { skill.Slug, revision.Name }
        ).ToDictionaryAsync(skill => skill.Slug, skill => skill.Name, cancellationToken);
        if (published.Count == 0)
            return [];

        var slugs = published.Keys.ToArray();
        var eligible = personIds.ToArray();
        var levels = await db
            .ReviewLevelOutcomes.Where(row =>
                eligible.Contains(row.PersonId) && slugs.Contains(row.SkillSlug)
            )
            .OrderByDescending(row => row.ConfirmedAt)
            .ThenByDescending(row => row.ReviewId)
            .Select(row => new
            {
                row.PersonId,
                row.SkillSlug,
                row.LevelLabel,
                row.IsWithdrawn,
            })
            .ToArrayAsync(cancellationToken);
        var experience = await db
            .ConfirmedExperience.Where(row =>
                eligible.Contains(row.PersonId) && slugs.Contains(row.SkillSlug)
            )
            .OrderByDescending(row => row.ConfirmedAt)
            .ThenByDescending(row => row.ReviewId)
            .Select(row => new
            {
                row.PersonId,
                row.SkillSlug,
                ActiveMonths = row.Content.RootElement.GetProperty("ActiveMonths").GetDecimal(),
            })
            .ToArrayAsync(cancellationToken);

        var confirmedLevels = levels
            .DistinctBy(row => (row.PersonId, row.SkillSlug))
            .Where(row => !row.IsWithdrawn && row.LevelLabel != null)
            .ToDictionary(row => (row.PersonId, row.SkillSlug), row => row.LevelLabel);
        var confirmedMonths = experience
            .DistinctBy(row => (row.PersonId, row.SkillSlug))
            .Where(row => row.ActiveMonths > 0)
            .ToDictionary(row => (row.PersonId, row.SkillSlug), row => (decimal?)row.ActiveMonths);

        return confirmedLevels
            .Keys.Union(confirmedMonths.Keys)
            .Select(key => new ProfessionalExpertise(
                key.PersonId,
                published[key.SkillSlug],
                confirmedLevels.GetValueOrDefault(key),
                confirmedMonths.GetValueOrDefault(key)
            ))
            .ToArray();
    }
}
