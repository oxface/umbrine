using Microsoft.EntityFrameworkCore;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Catalogue;

internal sealed class ProjectTimeReportingDirectory(ProjectsDbContext db)
    : IProjectTimeReportingDirectory
{
    public async Task<Project?> FindProjectForWorkDateAsync(
        Guid personId,
        DateOnly workDate,
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        var projects = await ProjectQueries.LoadAsync(
            EligibleProjects(personId, workDate).Where(project => project.Id == projectId),
            cancellationToken
        );
        return projects.SingleOrDefault();
    }

    public async Task<IReadOnlyList<Project>> ListProjectsForWorkDateAsync(
        Guid personId,
        DateOnly workDate,
        CancellationToken cancellationToken
    ) => await ProjectQueries.LoadAsync(EligibleProjects(personId, workDate), cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListReviewedProjectIdsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await db
            .Projects.Where(project =>
                project.TimeReportReviewerPersonId == reviewerPersonId
                || project.TimeReportSubstituteReviewerPersonId == reviewerPersonId
            )
            .Select(project => project.Id)
            .OrderBy(id => id)
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<Project>> ListInternalProjectsAsync(
        CancellationToken cancellationToken
    ) =>
        await ProjectQueries.LoadAsync(
            db.Projects.Where(project => project.CustomerAccountId == null),
            cancellationToken
        );

    public Task<ProjectTimeReportReviewer?> FindReviewersAsync(
        Guid projectId,
        CancellationToken cancellationToken
    ) =>
        db
            .Projects.Where(project => project.Id == projectId)
            .Select(project => new ProjectTimeReportReviewer(
                project.TimeReportReviewerPersonId,
                project.TimeReportSubstituteReviewerPersonId
            ))
            .SingleOrDefaultAsync(cancellationToken);

    private IQueryable<ProjectDefinition> EligibleProjects(Guid personId, DateOnly workDate)
    {
        var eligibleIds = db
            .Assignments.Where(assignment =>
                assignment.PersonId == personId
                && assignment.Period.StartsOn <= workDate
                && (assignment.Period.EndsOn == null || assignment.Period.EndsOn >= workDate)
            )
            .Select(assignment => assignment.ProjectId);

        return db.Projects.Where(project => eligibleIds.Contains(project.Id));
    }
}
