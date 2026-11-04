using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria;

internal static class CriterionProjections
{
    internal static CriterionDraft ToDraft(this CriterionRevisionRow revision) =>
        new(
            revision.Name,
            revision.Description,
            revision
                .Levels.OrderBy(level => level.Position)
                .Select(level => new RubricLevelDraft(level.Key, level.Label, level.Description))
                .ToArray()
        );

    internal static CriterionRevision ToDetail(this CriterionRevisionRow revision) =>
        new(revision.Number, revision.ToDraft(), revision.Context, revision.IsPublished);

    internal static CriterionScaleDefaults ToDetail(this CriterionDefaultsRow defaults) =>
        new(
            defaults.Version,
            defaults
                .Levels.OrderBy(level => level.Position)
                .Select(level => new RatingScaleLevel(level.Key, level.Label))
                .ToArray()
        );
}
