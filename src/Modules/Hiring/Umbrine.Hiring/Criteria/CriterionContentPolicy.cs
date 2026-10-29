using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria;

// Domain constraints shared by aggregate mutations and complete-generation validation.
internal static class CriterionContentPolicy
{
    internal static void ValidateScale(IReadOnlyList<RatingScaleLevel> scale, bool complete = true)
    {
        if (
            scale.Count is < 2 or > 10
            || scale.Any(x =>
                x is null
                || string.IsNullOrWhiteSpace(x.Key)
                || x.Key.Length > 64
                || (complete && string.IsNullOrWhiteSpace(x.Label))
                || x.Label.Length > 100
            )
            || scale.Select(x => x.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                != scale.Count
        )
            throw new HiringValidationException("hiring.scale.invalid");
    }

    internal static void Validate(CriterionDraft draft, string context, bool complete)
    {
        if (
            draft.Name.Length > 200
            || draft.Description.Length > 8000
            || context.Length > 16000
            || draft.Levels is null
            || draft.Levels.Any(x => x is null || x.Description.Length > 8000)
        )
            throw new HiringValidationException("hiring.criterion.too-long");

        ValidateScale(
            draft.Levels.Select(x => new RatingScaleLevel(x.Key, x.Label)).ToArray(),
            complete
        );
        if (
            complete
            && (
                string.IsNullOrWhiteSpace(draft.Name)
                || string.IsNullOrWhiteSpace(draft.Description)
                || draft.Levels.Any(x => string.IsNullOrWhiteSpace(x.Description))
            )
        )
            throw new HiringValidationException("hiring.criterion.incomplete");
    }
}
