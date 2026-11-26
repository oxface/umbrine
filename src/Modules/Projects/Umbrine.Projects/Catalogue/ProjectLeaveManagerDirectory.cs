using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Catalogue;

internal sealed class ProjectLeaveManagerDirectory(ProjectsDbContext db)
    : ILeaveProjectManagerDirectory
{
    public async Task<IReadOnlyList<LeaveProjectManager>> ListAsync(
        Guid personId,
        DateOnly startOn,
        DateOnly endOn,
        CancellationToken cancellationToken
    )
    {
        var assigned = ProjectQueries
            .AssignmentsOverlapping(db, personId, startOn, endOn)
            .Select(assignment => assignment.ProjectId);
        return await db
            .Projects.Where(project =>
                project.ManagerPersonId.HasValue && assigned.Contains(project.Id)
            )
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .Select(project => new LeaveProjectManager(
                project.ManagerPersonId!.Value,
                project.Name
            ))
            .ToArrayAsync(cancellationToken);
    }
}
