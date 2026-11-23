namespace Umbrine.TimeReporting;

internal sealed record WorkAttribution
{
    private WorkAttribution() { }

    public WorkAttribution(Guid projectId, Guid articleId, string projectName, string articleName)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(projectId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(articleId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentException.ThrowIfNullOrWhiteSpace(articleName);

        ProjectId = projectId;
        ArticleId = articleId;
        ProjectName = projectName;
        ArticleName = articleName;
    }

    public Guid ProjectId { get; private init; }
    public Guid ArticleId { get; private init; }
    public string ProjectName { get; private init; } = null!;
    public string ArticleName { get; private init; } = null!;
}
