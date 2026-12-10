using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Catalogue;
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
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var result = await StageAssignmentAsync(projectId, request, cancellationToken);
        await history.SaveAsync(
            "projects.assignment.created",
            "assignment",
            result.Id,
            result,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    public async Task<IReadOnlyList<ProjectAssignment>> AssignTeamMembersAsync(
        Guid projectId,
        AssignProjectTeamMembers request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAssignmentsAsync(cancellationToken);
        var people = request.PersonIds;
        if (
            people is null
            || people.Count is 0 or > 200
            || people.Distinct().Count() != people.Count
        )
            throw new ProjectValidationException("projects.team.assignment-selection-invalid");

        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var project = await LoadProjectAsync(projectId, cancellationToken);
        project.EnsureActive();
        var team = await db
            .Teams.AsNoTracking()
            .Include(item => item.Members)
            .SingleOrDefaultAsync(
                item =>
                    item.Id == request.TeamId
                    && item.ProjectLinks.Any(link => link.ProjectId == projectId),
                cancellationToken
            )
            ?? throw new ProjectNotFoundException();
        team.EnsureRosterContains(people);
        var assignments = await StageAssignmentsAsync(
            projectId,
            people,
            request.Responsibility,
            AssignmentPeriod.Create(request.StartsOn, request.EndsOn),
            cancellationToken
        );

        foreach (var assignment in assignments)
            history.Stage("projects.assignment.created", "assignment", assignment.Id, assignment);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return assignments;
    }

    /// <summary>Requires <see cref="ProjectPermissions.ManageAssignments"/> and stages an ordinary assignment for an active project and an applied person.</summary>
    /// <remarks>
    /// The caller must hold the organization's participation lock in a transaction on this Projects context.
    /// The assignment stays tracked in this context and the returned DTO does not imply persistence.
    /// The caller stages history, saves the changes, and commits the transaction. This method does not flush or commit.
    /// </remarks>
    /// <exception cref="AccessDeniedException">The caller lacks assignment management authority.</exception>
    /// <exception cref="ProjectNotFoundException">The project or applied person was not found in the organization.</exception>
    /// <exception cref="ProjectValidationException">The project has ended, or the assignment period or responsibility is invalid.</exception>
    internal async Task<ProjectAssignment> StageAssignmentAsync(
        Guid projectId,
        CreateProjectAssignment request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAssignmentsAsync(cancellationToken);
        var project = await LoadProjectAsync(projectId, cancellationToken);
        project.EnsureActive();
        var assignments = await StageAssignmentsAsync(
            projectId,
            [request.PersonId],
            request.Responsibility,
            AssignmentPeriod.Create(request.StartsOn, request.EndsOn),
            cancellationToken
        );
        return assignments[0];
    }

    private async Task<ProjectAssignment[]> StageAssignmentsAsync(
        Guid projectId,
        IReadOnlyList<Guid> personIds,
        string responsibility,
        AssignmentPeriod period,
        CancellationToken cancellationToken
    )
    {
        var applied = (await personnel.ListAsync(cancellationToken))
            .Select(person => person.Id)
            .ToHashSet();
        if (!personIds.All(applied.Contains))
            throw new ProjectNotFoundException();

        var assignments = personIds
            .Select(personId =>
                Assignment.Create(
                    db.OrganizationId,
                    Guid.CreateVersion7(),
                    projectId,
                    personId,
                    period,
                    responsibility
                )
            )
            .ToArray();
        db.Assignments.AddRange(assignments);

        return assignments.Select(ToAssignment).ToArray();
    }

    public async Task<ProjectAssignment> EndAssignmentAsync(
        Guid projectId,
        Guid assignmentId,
        EndProjectAssignment request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAssignmentsAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var assignment = await db.Assignments.SingleOrDefaultAsync(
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
            await transaction.CommitAsync(cancellationToken);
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

    private async Task<ProjectDefinition> LoadProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken
    ) =>
        await db
            .Projects.AsNoTracking()
            .SingleOrDefaultAsync(project => project.Id == projectId, cancellationToken)
        ?? throw new ProjectNotFoundException();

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
