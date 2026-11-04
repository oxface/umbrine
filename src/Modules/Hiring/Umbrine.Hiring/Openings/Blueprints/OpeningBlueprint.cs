using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Openings.Blueprints;

internal sealed class OpeningBlueprint
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningId { get; private set; }
    public long Version { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public int? TotalMinutes { get; private set; }
    private List<BlueprintSection> sections = [];

    public IReadOnlyList<BlueprintSection> Sections => sections.AsReadOnly();
    public string Context { get; private set; } = "";
    public string SourceVersion { get; private set; } = "";

    internal static OpeningBlueprint Create(Guid organization, Guid opening) =>
        new() { OrganizationId = organization, OpeningId = opening };

    internal void Save(SaveOpeningBlueprint request, string sourceVersion)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        OpeningBlueprintRules.Validate(request.Content, request.Context);
        Name = request.Content.Name;
        Description = request.Content.Description;
        TotalMinutes = request.Content.TotalMinutes;
        sections = request
            .Content.Sections.Select(
                (section, position) =>
                    BlueprintSection.Create(OrganizationId, OpeningId, section, position)
            )
            .ToList();

        Context = request.Context;
        SourceVersion = sourceVersion;
        Version++;
    }
}
