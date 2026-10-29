using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria;

// Initial business default; authors may select a different scale for a criterion.
public static class CriterionRatingScales
{
    public static IReadOnlyList<RatingScaleLevel> Proficiency { get; } =
        Array.AsReadOnly<RatingScaleLevel>([
            new("none", "None"),
            new("basic", "Basic"),
            new("good", "Good"),
            new("strong", "Strong"),
            new("expert", "Expert"),
        ]);
}
