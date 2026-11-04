using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Openings.Blueprints;

internal static class BlueprintProjections
{
    internal static OpeningBlueprintContent ToContent(this OpeningBlueprint blueprint) =>
        new(
            blueprint.Name,
            blueprint.Description,
            blueprint.TotalMinutes,
            blueprint
                .Sections.OrderBy(section => section.Position)
                .Select(section => new OpeningBlueprintSection(
                    section.Key,
                    section.Title,
                    section.Objective,
                    section.Responsibility,
                    section.Minutes,
                    section
                        .Criteria.OrderBy(reference => reference.Position)
                        .Select(reference => reference.CriterionSlug)
                        .ToArray()
                ))
                .ToArray()
        );
}
