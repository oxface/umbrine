using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Assignments;

internal sealed class ProjectAssignmentOperations(
    ProjectsDbContext db,
    IBusinessPermissions permissions,
    IPersonnelDirectory personnel,
    IActorContextAccessor actors,
    IProjectTimeReportingDirectory reporting,
    ProjectHistory history
) : IProjectAssignments
{
    public async Task<IReadOnlyList<ProjectAssignmentCandidate>> ListAssignmentCandidatesAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAssignmentsAsync(cancellationToken);

        return (await personnel.ListAsync(cancellationToken))
            .Select(person => new ProjectAssignmentCandidate(
                person.Id,
                person.DisplayName,
                person.Slug
            ))
            .ToArray();
    }

    public async Task<IReadOnlyList<ProjectAssignment>> ListAssignmentsAsync(
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAssignmentsAsync(cancellationToken);
        await EnsureProjectExistsAsync(projectId, cancellationToken);

        var assignments = await db
            .Assignments.AsNoTracking()
            .Where(assignment => assignment.ProjectId == projectId)
            .OrderBy(assignment => assignment.Period.StartsOn)
            .ThenBy(assignment => assignment.Id)
            .ToArrayAsync(cancellationToken);

        return assignments.Select(ToAssignment).ToArray();
    }

    public async Task<ProjectAssignment> CreateAssignmentAsync(
        Guid projectId,
        CreateProjectAssignment request,
        CancellationToken cancellationToken
    )
    {
        var result = await StageAssignmentAsync(projectId, request, cancellationToken);
        await history.SaveAsync(
            "projects.assignment.created",
            "assignment",
            result.Id,
            result,
            cancellationToken
        );

        return result;
    }

    /// <summary>Stages an authorized ordinary assignment. The caller audits and commits it.</summary>
    internal async Task<ProjectAssignment> StageAssignmentAsync(
        Guid projectId,
        CreateProjectAssignment request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAssignmentsAsync(cancellationToken);
        var assignment = Assignment.Create(
            db.OrganizationId,
            Guid.CreateVersion7(),
            projectId,
            request.PersonId,
            AssignmentPeriod.Create(request.StartsOn, request.EndsOn),
            request.Responsibility
        );

        await EnsureProjectExistsAsync(projectId, cancellationToken);
        if (
            !(await personnel.ListAsync(cancellationToken)).Any(person =>
                person.Id == request.PersonId
            )
        )
            throw new ProjectNotFoundException();

        db.Assignments.Add(assignment);

        return ToAssignment(assignment);
    }

    public async Task<ProjectAssignment> EndAssignmentAsync(
        Guid projectId,
        Guid assignmentId,
        EndProjectAssignment request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAssignmentsAsync(cancellationToken);
        var assignment =
            await db.Assignments.SingleOrDefaultAsync(
                record => record.Id == assignmentId && record.ProjectId == projectId,
                cancellationToken
            ) ?? throw new ProjectNotFoundException();
        if (!assignment.End(request.EndsOn))
            return ToAssignment(assignment);

        var result = ToAssignment(assignment);
        try
        {
            await history.SaveAsync(
                "projects.assignment.ended",
                "assignment",
                assignment.Id,
                result,
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectConflictException();
        }

        return result;
    }

    public async Task<IReadOnlyList<Project>> ListMyProjectsForDateAsync(
        DateOnly workDate,
        CancellationToken cancellationToken
    )
    {
        var userId = Guid.Parse(actors.Current.RequireIdentifiedActor().Id!.Value);
        var person = await personnel.FindByUserAsync(userId, cancellationToken);
        if (person is null)
            return [];

        return await reporting.ListProjectsForWorkDateAsync(person.Id, workDate, cancellationToken);
    }

    /// <summary>Returns dated overlaps only where the caller can read project assignments.</summary>
    internal async Task<ILookup<Guid, ExpertAssignmentOverlap>?> ListVisibleOverlapsAsync(
        Guid[] personIds,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    )
    {
        if (!await CanManageAssignmentsAsync(cancellationToken))
            return null;

        var rows = await (
            from assignment in db.Assignments.AsNoTracking()
            join project in db.Projects.AsNoTracking()
                on new { assignment.OrganizationId, assignment.ProjectId } equals new
                {
                    project.OrganizationId,
                    ProjectId = project.Id,
                }
            where
                personIds.Contains(assignment.PersonId)
                && assignment.Period.StartsOn <= endsOn
                && (assignment.Period.EndsOn == null || assignment.Period.EndsOn >= startsOn)
            orderby assignment.Period.StartsOn, project.Name, assignment.Id
            select new
            {
                assignment.PersonId,
                assignment.Responsibility,
                assignment.Period.StartsOn,
                assignment.Period.EndsOn,
                project.Name,
            }
        ).ToArrayAsync(cancellationToken);
        return rows.ToLookup(
            row => row.PersonId,
            row => new ExpertAssignmentOverlap(
                row.Name,
                row.Responsibility,
                row.StartsOn < startsOn ? startsOn : row.StartsOn,
                row.EndsOn is { } end && end <= endsOn ? end : endsOn
            )
        );
    }

    private Task<bool> CanManageAssignmentsAsync(CancellationToken cancellationToken) =>
        permissions.IsAllowedAsync(ProjectPermissions.ManageAssignments, cancellationToken);

    private async Task EnsureCanManageAssignmentsAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAssignmentsAsync(cancellationToken))
            throw new AccessDeniedException();
    }

    private async Task EnsureProjectExistsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        if (!await db.Projects.AnyAsync(project => project.Id == projectId, cancellationToken))
            throw new ProjectNotFoundException();
    }

    private static ProjectAssignment ToAssignment(Assignment assignment) =>
        new(
            assignment.Id,
            assignment.ProjectId,
            assignment.PersonId,
            assignment.Responsibility,
            assignment.Period.StartsOn,
            assignment.Period.EndsOn
        );
}
