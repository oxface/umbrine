using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.Catalogue;

internal sealed partial class ProjectCatalogueOperations
{
    public async Task<IReadOnlyList<ProjectAssignmentEnding>> PreviewAsync(
        Guid projectId,
        DateOnly endsOn,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanEndProjectsAsync(cancellationToken);
        var project = await LoadProjectAsync(projectId, cancellationToken);
        project.EnsureActive();
        return (await LoadAssignmentEndingsAsync(projectId, endsOn, cancellationToken))
            .Select(assignment => new ProjectAssignmentEnding(
                assignment.Id,
                assignment.PersonId,
                assignment.Responsibility,
                assignment.Period.StartsOn,
                assignment.Period.EndsOn
            ))
            .ToArray();
    }

    public Task<Project> CompleteAsync(
        Guid projectId,
        CompleteProject request,
        CancellationToken cancellationToken
    ) =>
        EndProjectAsync(
            projectId,
            request.EndsOn,
            request.Assignments,
            project => project.Complete(request.EndsOn),
            "projects.project.completed",
            cancellationToken
        );

    public Task<Project> CancelAsync(
        Guid projectId,
        CancelProject request,
        CancellationToken cancellationToken
    ) =>
        EndProjectAsync(
            projectId,
            request.EndsOn,
            request.Assignments,
            project => project.Cancel(request.EndsOn, request.Reason),
            "projects.project.cancelled",
            cancellationToken
        );

    public async Task<CustomerAccount> CloseCustomerAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var account = await LoadCustomerAccountAsync(accountId, cancellationToken);
        var hasActiveProjects = await db.Projects.AnyAsync(
            project =>
                project.CustomerAccountId == accountId && project.Status == ProjectStatus.Active,
            cancellationToken
        );
        if (account.Close(hasActiveProjects, clock.GetUtcNow()))
        {
            history.Stage(
                "projects.customer-account.closed",
                AccountSubject,
                account.Id,
                new { account.ClosedAt }
            );
            await SaveLifecycleAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new(account.Id, account.Name, account.ClosedAt);
    }

    private async Task<Project> EndProjectAsync(
        Guid projectId,
        DateOnly endsOn,
        IReadOnlyList<ConfirmedAssignmentEnding>? confirmed,
        Action<ProjectDefinition> end,
        string action,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanEndProjectsAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var project = await LoadProjectAsync(projectId, cancellationToken);
        project.EnsureActive();
        var assignments = await LoadAssignmentEndingsAsync(projectId, endsOn, cancellationToken);
        var expected = assignments.Select(item => new ConfirmedAssignmentEnding(
            item.Id,
            item.Period.EndsOn
        ));
        if (
            confirmed is null
            || confirmed.Count != assignments.Length
            || !expected.ToHashSet().SetEquals(confirmed)
        )
            throw new ProjectLifecycleConflictException();

        end(project);
        foreach (var assignment in assignments)
        {
            var previousEndsOn = assignment.Period.EndsOn;
            assignment.EndWithProject(endsOn);
            history.Stage(
                "projects.assignment.ended",
                "assignment",
                assignment.Id,
                new
                {
                    ProjectId = projectId,
                    PreviousEndsOn = previousEndsOn,
                    EndsOn = endsOn,
                }
            );
        }

        history.Stage(
            action,
            ProjectSubject,
            projectId,
            new
            {
                project.EndedOn,
                project.CancellationReason,
                Assignments = confirmed,
            }
        );
        await SaveLifecycleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ProjectQueries.ToProject(project);
    }

    private async Task<Assignment[]> LoadAssignmentEndingsAsync(
        Guid projectId,
        DateOnly endsOn,
        CancellationToken cancellationToken
    )
    {
        ProjectDefinition.EnsureValidEndDate(endsOn);
        var assignments = await db
            .Assignments.Where(item =>
                item.ProjectId == projectId
                && (item.Period.EndsOn == null || item.Period.EndsOn > endsOn)
            )
            .OrderBy(item => item.Period.StartsOn)
            .ThenBy(item => item.Id)
            .ToArrayAsync(cancellationToken);

        if (assignments.Any(item => item.Period.StartsOn > endsOn))
            throw new ProjectValidationException("projects.project.end-before-assignment");

        return assignments;
    }

    private async Task<CustomerAccountRecord> LoadCustomerAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken
    ) =>
        await db.CustomerAccounts.SingleOrDefaultAsync(
            item => item.Id == accountId,
            cancellationToken
        ) ?? throw new ProjectNotFoundException();

    private async Task EnsureCanEndProjectsAsync(CancellationToken cancellationToken)
    {
        await EnsureCanManageCatalogueAsync(cancellationToken);
        if (
            !await permissions.IsAllowedAsync(
                ProjectPermissions.ManageAssignments,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }

    private async Task SaveLifecycleAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ProjectLifecycleConflictException();
        }
    }
}
