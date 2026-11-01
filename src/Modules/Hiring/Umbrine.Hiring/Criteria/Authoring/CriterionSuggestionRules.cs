using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Inference;

namespace Umbrine.Hiring.Criteria.Authoring;

/// <summary>Shared admission for criterion reuse, creation and revision proposals.</summary>
public static class CriterionSuggestionRules
{
    public static void Validate(
        IReadOnlyList<CriterionSuggestion> criteria,
        IReadOnlyList<RatingScaleLevel> scale
    )
    {
        ValidateDecisions(criteria);
        foreach (var item in criteria)
        {
            if (item.Action == CriterionSuggestionAction.Create)
            {
                if (item.Content is null)
                    throw new InferenceException(InferenceFailure.InvalidOutput);
                CriterionDraftRules.Validate(item.Content, scale);
            }
            else if (item.Action == CriterionSuggestionAction.Revise)
            {
                if (item.Content is null)
                    throw new InferenceException(InferenceFailure.InvalidOutput);
                try
                {
                    CriterionContentPolicy.Validate(item.Content, "", complete: true);
                }
                catch (HiringValidationException)
                {
                    throw new InferenceException(InferenceFailure.InvalidOutput);
                }
            }
        }
    }

    internal static void ValidateDecisions(IReadOnlyList<CriterionSuggestion> criteria)
    {
        if (criteria is null || criteria.Count > 100)
            throw new InferenceException(InferenceFailure.InvalidOutput);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var targets = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in criteria)
        {
            if (
                item is null
                || string.IsNullOrWhiteSpace(item.Key)
                || item.Key.Length > 100
                || !keys.Add(item.Key)
                || !Enum.IsDefined(item.Action)
                || item.ChangeIntent is { } intent && !Enum.IsDefined(intent)
                || string.IsNullOrWhiteSpace(item.CriterionName)
                || item.CriterionName.Length > 200
                || string.IsNullOrWhiteSpace(item.Reason)
                || item.Reason.Length > 2000
            )
                throw new InferenceException(InferenceFailure.InvalidOutput);
            if (item.Action == CriterionSuggestionAction.Create)
            {
                if (
                    item.CriterionSlug is not null
                    || item.Revision is not null
                    || item.ExpectedVersion is not null
                    || item.ChangeIntent is not null
                )
                    throw new InferenceException(InferenceFailure.InvalidOutput);
            }
            else
            {
                if (
                    string.IsNullOrWhiteSpace(item.CriterionSlug)
                    || item.CriterionSlug.Length > 100
                    || item.Revision is not > 0
                    || item.ExpectedVersion is not > 0
                    || !targets.Add(item.CriterionSlug)
                )
                    throw new InferenceException(InferenceFailure.InvalidOutput);
                if (
                    item.Action == CriterionSuggestionAction.Reuse
                    && (
                        item.Content is not null
                        || item.ChangeIntent == CriterionChangeIntent.Extend
                    )
                )
                    throw new InferenceException(InferenceFailure.InvalidOutput);
            }
        }
    }
}
