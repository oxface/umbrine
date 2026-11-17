using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Assistance;

/// <summary>Checks exact requirement coverage and admitted citations for objective and PPR assistance.</summary>
public static class CoverageRules
{
    public static void Validate(
        IReadOnlyList<RequirementCoverage> items,
        IReadOnlyCollection<string> requirements,
        IReadOnlySet<string> evidence
    )
    {
        if (
            items.Any(x => x is null)
            || items.Count != requirements.Count
            || items.Select(x => x.RequirementKey).Distinct(StringComparer.Ordinal).Count()
                != requirements.Count
        )
            throw new InvalidOperationException("Coverage must match the admitted scope.");
        foreach (var item in items)
            if (
                !requirements.Contains(item.RequirementKey)
                || !Enum.IsDefined(item.Outcome)
                || string.IsNullOrWhiteSpace(item.Explanation)
                || item.Explanation.Length > 8000
                || item.EvidenceKeys is null
                || item.EvidenceKeys.Count > 500
                || item.EvidenceKeys.Any(x => !evidence.Contains(x))
                || item.VerificationQuestions is null
                || item.VerificationQuestions.Count > 20
                || item.VerificationQuestions.Any(x =>
                    string.IsNullOrWhiteSpace(x) || x.Length > 2000
                )
                || item.Outcome is CoverageOutcome.Supported or CoverageOutcome.Partial
                    && item.EvidenceKeys.Count == 0
            )
                throw new InvalidOperationException("Invalid coverage finding or citation.");
    }

    public static CoverageRequirement[] Expand(
        string slug,
        int revision,
        SkillDraft skill,
        string levelKey,
        string? pointKey = null
    )
    {
        var level = skill.Levels.Single(x => x.Key == levelKey);
        var included =
            pointKey is not null
            || !level.IncludesLowerLevels
            || !string.IsNullOrWhiteSpace(level.LowerLevelExceptions)
                ? new[] { level }
                : skill.Levels.TakeWhile(x => x.Key != level.Key).Append(level).ToArray();
        return included
            .SelectMany(current =>
            {
                var points = pointKey is null
                    ? current.Points
                    : current.Points.Where(x => x.Key == pointKey).ToArray();
                CoverageRequirement Requirement(string? key, string description) =>
                    new(
                        $"{slug}@{revision}/{current.Key}/{key ?? "level"}",
                        $"{skill.Name}: {current.Label}. {current.Description} {description} {current.LowerLevelExceptions}",
                        new(slug, revision, current.Key, key)
                    );
                return points.Count == 0
                    ? new[] { Requirement(null, current.LowerLevelExceptions) }
                    : points
                        .Select(point =>
                            Requirement(
                                point.Key,
                                point.Description
                                    + (point.RequiredXp is { } xp ? $" Required XP: {xp}." : "")
                            )
                        )
                        .ToArray();
            })
            .DistinctBy(x => x.Key)
            .ToArray();
    }
}
