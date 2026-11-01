using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria.Authoring;

namespace Umbrine.Hiring.Openings.Authoring;

/// <summary>Opening-specific text, expectations and source choices, without authored shared rubrics.</summary>
internal sealed record OpeningPlan(
    string Name,
    string Description,
    IReadOnlyList<OpeningRequirementDraft> Requirements,
    OpeningScopePlan? Scope = null
);

internal sealed record OpeningScopePlan(
    OpeningTypeSuggestion? OpeningType,
    IReadOnlyList<OpeningAdditionalCriterionSelection> AdditionalCriteria
);

internal sealed record OpeningAdditionalCriterionSelection(
    CriterionSelection Criterion,
    string? TargetLevelKey,
    OpeningPriority? Priority,
    string AssessmentNotes
);
