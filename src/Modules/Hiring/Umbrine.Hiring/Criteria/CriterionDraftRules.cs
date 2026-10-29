using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Inference;

namespace Umbrine.Hiring.Criteria;

public static class CriterionDraftRules
{
    public static void ValidateScale(IReadOnlyList<RatingScaleLevel> scale)
    {
        if (
            scale.Count is < 2 or > 10
            || scale.Any(level =>
                level is null
                || string.IsNullOrWhiteSpace(level.Key)
                || level.Key.Length > 64
                || string.IsNullOrWhiteSpace(level.Label)
                || level.Label.Length > 100
            )
            || scale.Select(level => level.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                != scale.Count
        )
            throw new ArgumentException("Supply 2–10 distinct, named rating scale levels.");
    }

    public static void Validate(
        CriterionDraft proposal,
        IReadOnlyList<RatingScaleLevel>? ratingScale = null
    )
    {
        var scale = ratingScale ?? CriterionRatingScales.Proficiency;
        ValidateScale(scale);
        if (
            string.IsNullOrWhiteSpace(proposal.Name)
            || proposal.Name.Length > 200
            || string.IsNullOrWhiteSpace(proposal.Description)
            || proposal.Description.Length > 8000
            || proposal.Levels is null
            || proposal.Levels.Any(level =>
                level is null
                || string.IsNullOrWhiteSpace(level.Description)
                || level.Description.Length > 8000
            )
            || !proposal
                .Levels.Select(level => (level.Key, level.Label))
                .SequenceEqual(scale.Select(level => (level.Key, level.Label)))
        )
            throw new InferenceException(InferenceFailure.InvalidOutput);
    }
}
