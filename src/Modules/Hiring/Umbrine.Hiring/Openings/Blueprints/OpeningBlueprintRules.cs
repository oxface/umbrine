using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Openings.Blueprints;

/// <summary>Structural bounds and advisory time/coverage analysis shared by manual and assisted planning.</summary>
public static class OpeningBlueprintRules
{
    public static void Validate(OpeningBlueprintContent content, string context)
    {
        if (
            content is null
            || content.Name is null
            || content.Name.Length > 200
            || content.Description is null
            || content.Description.Length > 16000
            || content.TotalMinutes is <= 0 or > 1440
            || context is null
            || context.Length > 128000
            || content.Sections is null
            || content.Sections.Count > 50
            || content.Sections.Any(section =>
                section is null
                || string.IsNullOrWhiteSpace(section.Key)
                || section.Key.Length > 100
                || section.Title is null
                || section.Title.Length > 200
                || section.Objective is null
                || section.Objective.Length > 8000
                || section.Responsibility is null
                || section.Responsibility.Length > 200
                || section.Minutes is <= 0 or > 1440
                || section.CriterionSlugs is null
                || section.CriterionSlugs.Count > 100
                || section.CriterionSlugs.Any(slug =>
                    string.IsNullOrWhiteSpace(slug) || slug.Length > 100
                )
                || section.CriterionSlugs.Distinct(StringComparer.Ordinal).Count()
                    != section.CriterionSlugs.Count
            )
            || content.Sections.DistinctBy(section => section.Key).Count() != content.Sections.Count
        )
            throw new HiringValidationException("hiring.blueprint.invalid");
    }

    public static string[] IncludedCriteria(OpeningDetail opening) =>
        opening
            .Source.Criteria.Where(criterion =>
                !opening.Draft.Requirements.Any(requirement =>
                    requirement.CriterionSlug == criterion.CriterionSlug && requirement.IsExcluded
                )
            )
            .Select(criterion => criterion.CriterionSlug)
            .ToArray();

    /// <summary>New references must belong to the current included Opening scope; a manual draft may retain previously saved references for explicit repair.</summary>
    public static void ValidateReferences(
        OpeningBlueprintContent content,
        OpeningDetail opening,
        OpeningBlueprintContent? previous = null
    )
    {
        var allowed = IncludedCriteria(opening)
            .Concat(previous?.Sections.SelectMany(section => section.CriterionSlugs) ?? [])
            .ToHashSet(StringComparer.Ordinal);
        if (
            content
                .Sections.SelectMany(section => section.CriterionSlugs)
                .Any(slug => !allowed.Contains(slug))
        )
            throw new HiringValidationException("hiring.blueprint.criterion-invalid");
    }

    public static OpeningBlueprintAnalysis Analyze(
        OpeningBlueprintContent content,
        OpeningDetail opening
    )
    {
        var warnings = new List<OpeningBlueprintWarning>();
        var timings = new List<OpeningBlueprintTiming>();
        var included = IncludedCriteria(opening).ToHashSet(StringComparer.Ordinal);
        if (content.TotalMinutes is null)
            warnings.Add(new("budget-unknown"));
        if (content.Sections.Count == 0)
            warnings.Add(new("sections-empty"));
        int? elapsed = 0;
        string? previousResponsibility = null;
        foreach (var section in content.Sections)
        {
            var end =
                elapsed is { } start && section.Minutes is { } minutes
                    ? start + minutes
                    : (int?)null;
            var responsibility = section.Responsibility.Trim();
            timings.Add(
                new(
                    section.Key,
                    elapsed,
                    end,
                    previousResponsibility is { Length: > 0 }
                        && responsibility.Length > 0
                        && !string.Equals(
                            previousResponsibility,
                            responsibility,
                            StringComparison.OrdinalIgnoreCase
                        )
                )
            );
            elapsed = end;
            previousResponsibility = responsibility;
            if (string.IsNullOrWhiteSpace(section.Title))
                warnings.Add(new("title-missing", section.Key));
            if (responsibility.Length == 0)
                warnings.Add(new("responsibility-missing", section.Key));
            if (section.Minutes is null)
                warnings.Add(new("section-budget-unknown", section.Key));
            foreach (var slug in section.CriterionSlugs.Where(slug => !included.Contains(slug)))
                warnings.Add(new("criterion-unavailable", section.Key, slug));
        }

        foreach (
            var slug in included.Where(slug =>
                !content.Sections.Any(section => section.CriterionSlugs.Contains(slug))
            )
        )
            warnings.Add(new("criterion-uncovered", CriterionSlug: slug));
        var allocated = content.Sections.Sum(section => section.Minutes ?? 0);
        var unknown = content.Sections.Count(section => section.Minutes is null);
        var remaining = content.TotalMinutes - allocated;
        if (remaining < 0)
            warnings.Add(new("budget-exceeded"));
        else if (remaining > 0 && unknown == 0)
            warnings.Add(new("budget-unallocated"));
        return new(allocated, unknown, remaining, timings, warnings);
    }
}
