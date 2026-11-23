using Microsoft.EntityFrameworkCore;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.Catalogue;

internal static class ProjectQueries
{
    internal static async Task<Project[]> LoadAsync(
        IQueryable<ProjectDefinition> projects,
        CancellationToken cancellationToken
    )
    {
        var records = await projects
            .AsNoTracking()
            .Include(project => project.Articles)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToArrayAsync(cancellationToken);

        return records.Select(ToProject).ToArray();
    }

    internal static Project ToProject(ProjectDefinition project) =>
        new(
            project.Id,
            project.Name,
            project.CustomerAccountId,
            project
                .Articles.OrderBy(article => article.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(article => article.Id)
                .Select(article => new ProjectArticle(article.Id, article.Name))
                .ToArray()
        );
}
