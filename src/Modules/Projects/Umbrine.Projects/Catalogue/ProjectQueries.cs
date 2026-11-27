using Microsoft.EntityFrameworkCore;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Catalogue;

internal static class ProjectQueries
{
    internal static IQueryable<Assignment> AssignmentsOverlapping(
        ProjectsDbContext db,
        Guid personId,
        DateOnly startsOn,
        DateOnly endsOn
    ) =>
        db.Assignments.Where(assignment =>
            assignment.PersonId == personId
            && assignment.Period.StartsOn <= endsOn
            && (assignment.Period.EndsOn == null || assignment.Period.EndsOn >= startsOn)
        );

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
                .ToArray(),
            project.Status,
            project.EndedOn,
            project.CancellationReason
        );
}
