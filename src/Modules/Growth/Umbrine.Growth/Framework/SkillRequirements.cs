using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Framework;

/// <summary>Selects the rubric levels whose requirements can be inferred without interpreting written exceptions.</summary>
internal static class SkillRequirements
{
    public static IReadOnlyList<SkillLevelDraft> ForLevel(
        IReadOnlyList<SkillLevelDraft> levels,
        string levelKey,
        string? pointKey = null
    )
    {
        var level = levels.Single(x => x.Key == levelKey);
        // Written exceptions require human interpretation; they cannot imply every lower point.
        return
            pointKey is not null
            || !level.IncludesLowerLevels
            || !string.IsNullOrWhiteSpace(level.LowerLevelExceptions)
            ? [level]
            : levels.TakeWhile(x => x.Key != level.Key).Append(level).ToArray();
    }
}
