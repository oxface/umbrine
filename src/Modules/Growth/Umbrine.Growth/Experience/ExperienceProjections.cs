using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Experience;

internal static class ExperienceProjections
{
    internal static ExperienceDraft ToDraft(this ExperienceRow row) =>
        new(
            row.Title,
            row.Context,
            row.StartsOn,
            row.EndsOn,
            row.Frequency,
            row.Responsibilities,
            row.Skills.OrderBy(x => x.Position)
                .Select(x => new ExperienceSkill(x.SkillSlug, x.SkillName, x.ActiveMonths))
                .ToArray(),
            row.Evidence.OrderBy(x => x.Position)
                .Select(x => new RoadmapEvidence(x.Label, x.Url, x.SuppliedText))
                .ToArray()
        );

    internal static ExperienceDetail Detail(this ExperienceRow row) =>
        new(
            row.Id,
            row.Version,
            row.IsArchived,
            row.ToDraft(),
            decimal.Round(ExperienceMath.CalendarMonths(row.StartsOn, row.EndsOn), 4)
        );

    internal static ExperienceSnapshot Snapshot(this ExperienceRow row) =>
        new(row.Id, row.Version, row.ToDraft());
}

/// <summary>Identifies one skill estimate of an entry version, as used in review source origin keys.</summary>
internal sealed record ExperienceSourceKey(Guid EntryId, long Version, string SkillSlug);
