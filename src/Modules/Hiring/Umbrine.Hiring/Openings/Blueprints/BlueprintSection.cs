using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Openings.Blueprints;

internal sealed class BlueprintSection
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningId { get; private set; }
    public string Key { get; private set; } = "";
    public int Position { get; private set; }
    public string Title { get; private set; } = "";
    public string Objective { get; private set; } = "";
    public string Responsibility { get; private set; } = "";
    public int? Minutes { get; private set; }
    private List<BlueprintSectionCriterion> criteria = [];

    public IReadOnlyList<BlueprintSectionCriterion> Criteria => criteria.AsReadOnly();

    internal static BlueprintSection Create(
        Guid organization,
        Guid opening,
        OpeningBlueprintSection content,
        int position
    ) =>
        new()
        {
            OrganizationId = organization,
            OpeningId = opening,
            Key = content.Key,
            Title = content.Title,
            Objective = content.Objective,
            Responsibility = content.Responsibility,
            Minutes = content.Minutes,
            Position = position,
            criteria = content
                .CriterionSlugs.Select(
                    (slug, index) =>
                        BlueprintSectionCriterion.Create(
                            organization,
                            opening,
                            content.Key,
                            slug,
                            index
                        )
                )
                .ToList(),
        };
}

internal sealed class BlueprintSectionCriterion
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningId { get; private set; }
    public string SectionKey { get; private set; } = "";
    public string CriterionSlug { get; private set; } = "";
    public int Position { get; private set; }

    internal static BlueprintSectionCriterion Create(
        Guid organization,
        Guid opening,
        string section,
        string criterion,
        int position
    ) =>
        new()
        {
            OrganizationId = organization,
            OpeningId = opening,
            SectionKey = section,
            CriterionSlug = criterion,
            Position = position,
        };
}
