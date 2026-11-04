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
        if (draft.Levels is null || draft.Levels.Any(level => level is null))
            throw new HiringValidationException("hiring.criterion.too-long");
        Validate(
            draft.Name,
            draft.Description,
            context,
            draft.Levels.Select(level => new RatingScaleLevel(level.Key, level.Label)).ToArray(),
            draft.Levels.Select(level => level.Description).ToArray(),
            complete
        );
    }

    internal static void ValidatePublished(CriterionRevisionRow revision) =>
        Validate(
            revision.Name,
            revision.Description,
            revision.Context,
            revision.Levels.Select(level => new RatingScaleLevel(level.Key, level.Label)).ToArray(),
            revision.Levels.Select(level => level.Description).ToArray(),
            complete: true
        );

    private static void Validate(
        string name,
        string description,
        string context,
        IReadOnlyList<RatingScaleLevel> scale,
        IReadOnlyList<string> levelDescriptions,
        bool complete
    )
    {
        if (
            name.Length > 200
            || description.Length > 8000
            || context.Length > 16000
            || levelDescriptions.Any(value => value.Length > 8000)
        )
            throw new HiringValidationException("hiring.criterion.too-long");

        ValidateScale(scale, complete);
        if (
            complete
            && (
                string.IsNullOrWhiteSpace(name)
                || string.IsNullOrWhiteSpace(description)
                || levelDescriptions.Any(string.IsNullOrWhiteSpace)
            )
        )
            throw new HiringValidationException("hiring.criterion.incomplete");
    }
}
