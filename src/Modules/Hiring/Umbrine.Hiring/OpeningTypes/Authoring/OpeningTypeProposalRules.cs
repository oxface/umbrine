using System.Text.Json;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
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
        CriterionSuggestionRules.Validate(proposal.Criteria.ToArray(), scale);
    }
}
