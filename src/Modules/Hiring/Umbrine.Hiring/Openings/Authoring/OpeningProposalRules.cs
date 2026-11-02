using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;

namespace Umbrine.Hiring.Openings.Authoring;

public static class OpeningProposalRules
{
    public static void Validate(
        OpeningProposal proposal,
        OpeningSource source,
        IReadOnlyList<RatingScaleLevel>? scale = null
    )
    {
        if (
            proposal is null
            || proposal.Requirements is null
            || string.IsNullOrWhiteSpace(proposal.Name)
            || string.IsNullOrWhiteSpace(proposal.Description)
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);
        try
        {
            Opening.Validate(
                new(
                    proposal.Name,
                    proposal.Description,
                    "",
                    null,
                    [],
                    proposal.Requirements.ToArray()
                )
            );
        }
        catch (HiringValidationException)
        {
            throw new InferenceException(InferenceFailure.InvalidOutput);
        }

        var inherited = source.Criteria.Where(x => x.IsInherited).ToArray();
        if (proposal.Scope is { } scope)
        {
            if (
                scope.AdditionalCriteria is null
                || scope.AdditionalCriteria.Any(x => x is null || x.Criterion is null)
                || scope.OpeningType is { } type
                    && (
                        string.IsNullOrWhiteSpace(type.Slug)
                        || type.Slug.Length > 100
                        || type.Revision < 1
                        || type.ExpectedVersion < 1
                        || string.IsNullOrWhiteSpace(type.Reason)
                        || type.Reason.Length > 2000
                    )
            )
                throw new InferenceException(InferenceFailure.InvalidOutput);
            CriterionSuggestionRules.Validate(
                scope.AdditionalCriteria.Select(x => x.Criterion).ToArray(),
                scale ?? CriterionRatingScales.Proficiency
            );
            // Shared rubric edits stay in the criterion editor. This flow links or creates additions.
            if (
                scope.AdditionalCriteria.Any(x =>
                    x.Criterion.Action == CriterionSuggestionAction.Revise
                )
            )
                throw new InferenceException(InferenceFailure.InvalidOutput);
            if (source.Criteria.Count > 100)
                throw new InferenceException(InferenceFailure.InvalidOutput);
            foreach (var item in scope.AdditionalCriteria)
            {
                var content =
                    item.Criterion.Content
                    ?? source
                        .Criteria.SingleOrDefault(x =>
                            x.CriterionSlug == item.Criterion.CriterionSlug && !x.IsInherited
                        )
                        ?.Content;
                if (
                    content is null
                    || item.AssessmentNotes is null
                    || item.AssessmentNotes.Length > 8000
                    || item.Priority is { } priority && !Enum.IsDefined(priority)
                    || item.TargetLevelKey is { } key && !content.Levels.Any(x => x.Key == key)
                )
                    throw new InferenceException(InferenceFailure.InvalidOutput);
            }
        }

        if (
            proposal.Requirements.Count != inherited.Length
            || JsonSerializer.Serialize(proposal).Length > 200000
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);
        foreach (var requirement in proposal.Requirements)
        {
            var criterion = inherited.SingleOrDefault(x =>
                x.CriterionSlug == requirement.CriterionSlug
            );
            if (
                criterion is null
                || requirement.RevisionOverride is not null
                || requirement.TargetLevelKey is { } key
                    && !criterion.Content.Levels.Any(x => x.Key == key)
                || requirement.IsExcluded && !criterion.IsInherited
            )
                throw new InferenceException(InferenceFailure.InvalidOutput);
        }
    }
}
