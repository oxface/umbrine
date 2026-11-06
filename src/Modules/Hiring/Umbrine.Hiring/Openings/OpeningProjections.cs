using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.Openings;

internal static class OpeningProjections
{
    internal static OpeningDraft ToDraft(this Opening opening) =>
        new(
            opening.Name,
            opening.Description,
            opening.BackgroundNotes,
            opening.OpeningType,
            opening
                .AdditionalCriteria.OrderBy(reference => reference.Position)
                .Select(reference => new OpeningTypeCriterionReference(
                    reference.CriterionSlug,
                    reference.Revision
                ))
                .ToArray(),
            opening
                .Requirements.OrderBy(requirement => requirement.Position)
                .Select(requirement => new OpeningRequirementDraft(
                    requirement.CriterionSlug,
                    requirement.TargetLevelKey,
                    requirement.Priority,
                    requirement.AssessmentNotes,
                    requirement.IsExcluded
                )
                {
                    RevisionOverride = requirement.RevisionOverride,
                })
                .ToArray()
        )
        {
            Code = opening.Code,
        };
}
