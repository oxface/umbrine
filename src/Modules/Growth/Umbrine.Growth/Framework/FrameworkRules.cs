using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Framework;

internal static class FrameworkRules
{
    internal static void ValidateSkill(SkillDraft content, bool complete)
    {
        ValidateText(content.Name, content.Description, content.SourceText, complete);
        if (
            content.Levels is null
            || content.Levels.Count is < 1 or > 20
            || content.Levels.Any(x => x is null || !ValidKey(x.Key))
            || content.Levels.Select(x => x.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                != content.Levels.Count
        )
            throw new GrowthValidationException("growth.skill.levels-invalid");
        foreach (var level in content.Levels)
        {
            if (
                level.Label.Length > 100
                || level.Description.Length > 16000
                || level.LowerLevelExceptions.Length > 8000
                || level.Points is null
                || level.Points.Count > 100
                || level.Points.Any(x =>
                    x is null
                    || !ValidKey(x.Key)
                    || x.Description.Length > 16000
                    || x.RequiredXp is < 0 or > 1000000
                    || (
                        x.RequiredXp.HasValue
                        && decimal.Round(x.RequiredXp.Value, 4) != x.RequiredXp.Value
                    )
                )
            )
                throw new GrowthValidationException("growth.skill.levels-invalid");
            if (
                complete
                && (
                    string.IsNullOrWhiteSpace(level.Label)
                    || (string.IsNullOrWhiteSpace(level.Description) && level.Points.Count == 0)
                    || level.Points.Any(x => string.IsNullOrWhiteSpace(x.Description))
                    || (
                        !level.IncludesLowerLevels
                        && string.IsNullOrWhiteSpace(level.LowerLevelExceptions)
                    )
                )
            )
                throw new GrowthValidationException("growth.skill.incomplete");
        }

        // Review findings identify points by key across the skill's cumulative levels.
        var pointKeys = content.Levels.SelectMany(x => x.Points).Select(x => x.Key).ToArray();
        if (pointKeys.Distinct(StringComparer.OrdinalIgnoreCase).Count() != pointKeys.Length)
            throw new GrowthValidationException("growth.skill.levels-invalid");
    }

    internal static void ValidateProfile(TargetProfileDraft content, bool complete)
    {
        ValidateText(content.Name, content.Description, content.SourceText, complete);
        if (
            content.Requirements is null
            || content.Requirements.Count > 500
            || content.Requirements.Any(x =>
                x is null || x.Revision < 1 || !ValidKey(x.LevelKey) || x.SkillSlug.Length > 100
            )
            || content
                .Requirements.Select(x => x.SkillSlug)
                .Distinct(StringComparer.Ordinal)
                .Count() != content.Requirements.Count
        )
            throw new GrowthValidationException("growth.profile.requirements-invalid");
        if (complete && content.Requirements.Count == 0)
            throw new GrowthValidationException("growth.profile.incomplete");
    }

    private static void ValidateText(
        string name,
        string description,
        string sourceText,
        bool complete
    )
    {
        if (name.Length > 200 || description.Length > 16000 || sourceText.Length > 1000000)
            throw new GrowthValidationException("growth.framework.too-long");
        if (complete && string.IsNullOrWhiteSpace(name))
            throw new GrowthValidationException("growth.framework.name-required");
    }

    private static bool ValidKey(string key) =>
        !string.IsNullOrWhiteSpace(key) && key.Length <= 100;
}
