using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Inference;

namespace Umbrine.Hiring.Criteria;

public static class CriterionDraftRules
{
    public static void ValidateScale(IReadOnlyList<RatingScaleLevel> scale)
    {
        try
        {
            CriterionContentPolicy.ValidateScale(scale);
        }
        catch (HiringValidationException)
        {
            throw new ArgumentException("Supply 2–10 distinct, named rating scale levels.");
        }
    }

    public static void Validate(
        CriterionDraft proposal,
        IReadOnlyList<RatingScaleLevel>? ratingScale = null,
        CriterionProposalScope scope = CriterionProposalScope.WholeCriterion
    )
    {
        var scale = ratingScale ?? CriterionRatingScales.Proficiency;
        ValidateScale(scale);
        try
        {
            CriterionContentPolicy.Validate(
                proposal,
                "",
                complete: scope == CriterionProposalScope.WholeCriterion
            );
            if (
                !Enum.IsDefined(scope)
                || scope == CriterionProposalScope.Description
                    && string.IsNullOrWhiteSpace(proposal.Description)
                || scope == CriterionProposalScope.Rubric
                    && proposal.Levels.Any(x => string.IsNullOrWhiteSpace(x.Description))
            )
                throw new HiringValidationException("hiring.criterion.incomplete");
            if (
                !proposal
                    .Levels.Select(x => (x.Key, x.Label))
                    .SequenceEqual(scale.Select(x => (x.Key, x.Label)))
            )
                throw new HiringValidationException("hiring.scale.invalid");
        }
        catch (HiringValidationException)
        {
            throw new InferenceException(InferenceFailure.InvalidOutput);
        }
    }
}
