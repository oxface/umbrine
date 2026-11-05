using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings;

/// <summary>The included assessment criteria from current Opening requirements, independent of any authoring assistant.</summary>
public static class OpeningAssessmentScope
{
    public static string[] IncludedCriteria(OpeningDetail opening) =>
        opening
            .Source.Criteria.Where(criterion =>
                !opening.Draft.Requirements.Any(requirement =>
                    requirement.CriterionSlug == criterion.CriterionSlug && requirement.IsExcluded
                )
            )
            .Select(criterion => criterion.CriterionSlug)
            .ToArray();
}
