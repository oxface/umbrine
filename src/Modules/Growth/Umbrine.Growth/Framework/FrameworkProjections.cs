using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Framework;

internal static class FrameworkProjections
{
    internal static SkillDraft ToDraft(this SkillRevisionRow row) =>
        new(
            row.Name,
            row.Description,
            row.Levels.OrderBy(x => x.Position).Select(x => x.ToDraft()).ToArray()
        );

    internal static SkillRevision ToDetail(this SkillRevisionRow row) =>
        new(row.Number, row.ToDraft(), row.IsPublished);

    internal static SkillLevelDraft ToDraft(this SkillLevel row) =>
        new(
            row.Key,
            row.Label,
            row.Description,
            row.Points.OrderBy(x => x.Position)
                .Select(x => new RubricPointDraft(x.Key, x.Description, x.RequiredXp))
                .ToArray(),
            row.IncludesLowerLevels,
            row.LowerLevelExceptions
        );

    internal static TargetProfileDraft ToDraft(this TargetProfileRevisionRow row) =>
        new(
            row.Name,
            row.Description,
            row.Requirements.OrderBy(x => x.Position)
                .Select(x => new ProfileRequirement(x.SkillSlug, x.SkillRevision, x.LevelKey))
                .ToArray()
        );

    /// <summary>Projects a profile revision with requirement labels resolved by <see cref="ProfileRequirementLabels"/> or write validation.</summary>
    internal static TargetProfileRevision ToDetail(
        this TargetProfileRevisionRow row,
        IReadOnlyList<ProfileRequirementDetail> requirements
    ) => new(row.Number, row.ToDraft(), row.IsPublished, requirements);

    internal static SkillTag ToDetail(this SkillTagRow row) =>
        new(row.Id, row.Name, row.Group, row.Version);
}
