using Umbrine.Hiring.Criteria.Authoring;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

/// <summary>Opening type text and coverage choices; rubric generation is a subsequent graph step.</summary>
internal sealed record OpeningTypePlan(
    string Name,
    string Description,
    IReadOnlyList<CriterionSelection> Criteria
);
