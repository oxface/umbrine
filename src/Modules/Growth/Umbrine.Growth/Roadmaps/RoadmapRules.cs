using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Roadmaps;

internal static class RoadmapRules
{
    internal static void ValidatePlan(RoadmapPlan content, DateOnly today)
    {
        if (
            content.Notes.Length > 16000
            || content.StartsOn > content.EndsOn
            || content.Baselines is null
            || content.Baselines.Count > 500
            || content.Baselines.Any(x =>
                x is null
                || !ValidKey(x.SkillSlug)
                || !ValidKey(x.LevelKey)
                || x.Revision < 1
                || x.AssessedOn > today
                || string.IsNullOrWhiteSpace(x.Source)
                || x.Source.Length > 16000
                || x.Notes.Length > 16000
            )
            || content.Baselines.Select(x => x.SkillSlug).Distinct(StringComparer.Ordinal).Count()
                != content.Baselines.Count
            || (
                content.TargetProfile is { } profile
                && (!ValidKey(profile.Slug) || profile.Revision < 1)
            )
            || JsonSerializer.Serialize(content).Length > 1000000
        )
            throw new GrowthValidationException("growth.roadmap.plan-invalid");
    }

    internal static void ValidateObjective(RoadmapObjectiveDraft content)
    {
        if (
            content.Title.Length > 200
            || content.Activities.Length > 16000
            || content.EvidenceExpectations.Length > 16000
            || content.Requirements is null
            || content.Requirements.Count > 100
            || content.Requirements.Any(x =>
                x is null
                || !ValidKey(x.SkillSlug)
                || x.Revision < 1
                || !ValidKey(x.LevelKey)
                || (x.PointKey is not null && !ValidKey(x.PointKey))
            )
            || content.Requirements.Distinct().Count() != content.Requirements.Count
            || content.Progress is null
            || content.Progress.Count > 200
            || content.Progress.Any(x =>
                x is null
                || !ValidKey(x.Key)
                || x.Notes.Length > 16000
                || x.Evidence is null
                || x.Evidence.Count > 20
                || x.Evidence.Any(e =>
                    e is null
                    || e.Label.Length > 200
                    || e.SuppliedText.Length > 128000
                    || !ValidUrl(e.Url)
                )
            )
            || content.Progress.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count()
                != content.Progress.Count
            || JsonSerializer.Serialize(content).Length > 1000000
        )
            throw new GrowthValidationException("growth.objective.draft-invalid");
    }

    private static bool ValidKey(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 100;

    private static bool ValidUrl(string? url) =>
        url is null
        || (
            url.Length <= 2000
            && Uri.TryCreate(url, UriKind.Absolute, out var parsed)
            && parsed.Scheme is "https" or "http"
            && !string.IsNullOrEmpty(parsed.Host)
        );
}
