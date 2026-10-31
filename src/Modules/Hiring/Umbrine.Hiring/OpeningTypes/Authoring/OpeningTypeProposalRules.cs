using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Inference;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

public static class OpeningTypeProposalRules
{
    public static void Validate(OpeningTypeProposal proposal, IReadOnlyList<RatingScaleLevel> scale)
    {
        if (
            proposal is null
            || string.IsNullOrWhiteSpace(proposal.Name)
            || proposal.Name.Length > 200
            || string.IsNullOrWhiteSpace(proposal.Description)
            || proposal.Description.Length > 8000
            || proposal.Criteria is null
            || proposal.Criteria.Count is < 1 or > 100
            || JsonSerializer.Serialize(proposal).Length > 200000
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var targets = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in proposal.Criteria)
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
                    || item.Content is null
                    || item.ChangeIntent is not null
                )
                    throw new InferenceException(InferenceFailure.InvalidOutput);
                CriterionDraftRules.Validate(item.Content, scale);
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
                if (item.Action == CriterionSuggestionAction.Revise)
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
    }
}
