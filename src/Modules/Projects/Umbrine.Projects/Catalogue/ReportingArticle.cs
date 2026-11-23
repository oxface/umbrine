namespace Umbrine.Projects.Catalogue;

internal sealed class ReportingArticle
{
    private ReportingArticle() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public Guid ProjectId { get; private init; }
    public string Name { get; private set; } = "";

    internal static ReportingArticle Create(Guid organizationId, Guid projectId, string name) =>
        new()
        {
            OrganizationId = organizationId,
            Id = Guid.CreateVersion7(),
            ProjectId = projectId,
            Name = name,
        };

    internal void Rename(string name) => Name = name;
}
