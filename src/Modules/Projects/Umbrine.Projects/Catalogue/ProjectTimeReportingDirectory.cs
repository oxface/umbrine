using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Catalogue;

internal sealed class ProjectTimeReportingDirectory(ProjectsDbContext db)
    : IProjectTimeReportingDirectory,
        IOffboardingProjectHandover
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

    public async Task<IReadOnlyList<AssignedReportingProject>> ListAssignedReportingProjectsAsync(
        Guid personId,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    )
    {
        var assignments = await EligibleAssignments(personId, startsOn, endsOn)
            .Select(assignment => new
            {
                assignment.ProjectId,
                assignment.Period.StartsOn,
                assignment.Period.EndsOn,
            })
            .ToArrayAsync(cancellationToken);
        var projectIds = assignments
            .Select(assignment => assignment.ProjectId)
            .Distinct()
            .ToArray();
        if (projectIds.Length == 0)
            return [];

        var projects = await ProjectQueries.LoadAsync(
            db.Projects.Where(project => projectIds.Contains(project.Id)),
            cancellationToken
        );
        var covered = assignments.ToLookup(
            assignment => assignment.ProjectId,
            assignment => new ReportingAssignmentWindow(
                assignment.StartsOn < startsOn ? startsOn : assignment.StartsOn,
                assignment.EndsOn is { } end && end < endsOn ? end : endsOn
            )
        );

        return projects
            .Where(project => project.Articles.Count > 0)
            .OrderBy(project => project.Id)
            .Select(project => new AssignedReportingProject(
                project.Id,
                project.Name,
                project.Articles.OrderBy(article => article.Id).ToArray(),
                covered[project.Id]
                    .Distinct()
                    .OrderBy(window => window.StartsOn)
                    .ThenBy(window => window.EndsOn)
                    .ToArray()
            ))
            .ToArray();
    }

    public async Task<IReadOnlyList<OffboardingProjectReview>> ListProjectReviewsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await ReviewedProjects(reviewerPersonId)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Select(project => new OffboardingProjectReview(
                project.Id,
                project.Name,
                project.TimeReportReviewerPersonId == reviewerPersonId
                    ? OffboardingReviewerRole.Primary
                    : OffboardingReviewerRole.Substitute
            ))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListReviewedProjectIdsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await ReviewedProjects(reviewerPersonId)
            .Select(project => project.Id)
            .OrderBy(id => id)
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<ReviewedProject>> ListReviewedProjectsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await ReviewedProjects(reviewerPersonId)
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Select(project => new ReviewedProject(project.Id, project.Name))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<ProjectReviewDesignation>> ListReviewDesignationsAsync(
        CancellationToken cancellationToken
    ) => await ReviewDesignations(db.Projects).ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<ProjectReviewDesignation>> ListReviewedProjectDesignationsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    ) =>
        await ReviewDesignations(ReviewedProjects(reviewerPersonId))
            .ToArrayAsync(cancellationToken);

    private IQueryable<ProjectReviewDesignation> ReviewDesignations(
        IQueryable<ProjectDefinition> scope
    ) =>
        scope.Select(project => new ProjectReviewDesignation(
            project.Id,
            project.Name,
            new(project.TimeReportReviewerPersonId, project.TimeReportSubstituteReviewerPersonId),
            project.CustomerAccountId,
            db.CustomerAccounts.Where(account => account.Id == project.CustomerAccountId)
                .Select(account => account.Name)
                .FirstOrDefault()
        ));

    public async Task<IReadOnlyList<Guid>> ListAssignedPersonIdsAsync(
        Guid projectId,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    ) =>
        await db
            .Assignments.Where(assignment =>
                assignment.ProjectId == projectId
                && assignment.Period.StartsOn <= endsOn
                && (assignment.Period.EndsOn == null || assignment.Period.EndsOn >= startsOn)
            )
            .Select(assignment => assignment.PersonId)
            .Distinct()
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

    public Task<Guid?> FindOvertimeApproverAsync(
        Guid projectId,
        CancellationToken cancellationToken
    ) =>
        db
            .Projects.Where(project => project.Id == projectId)
            .Select(project => project.OvertimeApproverPersonId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListOvertimeProjectIdsAsync(
        Guid personId,
        CancellationToken cancellationToken
    ) =>
        await db
            .Projects.Where(project => project.OvertimeApproverPersonId == personId)
            .Select(project => project.Id)
            .ToArrayAsync(cancellationToken);

    private IQueryable<ProjectDefinition> ReviewedProjects(Guid reviewerPersonId) =>
        db.Projects.Where(project =>
            project.TimeReportReviewerPersonId == reviewerPersonId
            || project.TimeReportSubstituteReviewerPersonId == reviewerPersonId
        );

    private IQueryable<ProjectDefinition> EligibleProjects(Guid personId, DateOnly workDate)
    {
        var eligibleIds = EligibleAssignments(personId, workDate, workDate)
            .Select(assignment => assignment.ProjectId);

        return db.Projects.Where(project => eligibleIds.Contains(project.Id));
    }

    private IQueryable<Assignment> EligibleAssignments(
        Guid personId,
        DateOnly startsOn,
        DateOnly endsOn
    ) =>
        db.Assignments.Where(assignment =>
            assignment.PersonId == personId
            && assignment.Period.StartsOn <= endsOn
            && (assignment.Period.EndsOn == null || assignment.Period.EndsOn >= startsOn)
        );
}
