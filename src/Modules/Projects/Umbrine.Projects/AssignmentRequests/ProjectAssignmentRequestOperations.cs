using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.AssignmentRequests;

internal sealed class ProjectAssignmentRequestOperations(
    ProjectsDbContext db,
    IBusinessPermissions permissions,
    IPersonnelDirectory personnel,
    IActorContextAccessor actors,
    TimeProvider clock,
    ProjectAssignmentOperations assignments,
    ProjectHistory history
) : IProjectAssignmentRequests
{
    public async Task<IReadOnlyList<ProjectAssignmentRequestItem>> ListMineAsync(
        CancellationToken cancellationToken
    )
    {
        var person = await FindRequesterAsync(cancellationToken);
        if (person is null)
            return [];

        return await ListAsync(
            db.AssignmentRequests.Where(item => item.PersonId == person.Id),
            cancellationToken
        );
    }

    public async Task<ProjectAssignmentRequestItem> RequestAsync(
        RequestProjectAssignment request,
        CancellationToken cancellationToken
    )
    {
        var person =
            await FindRequesterAsync(cancellationToken) ?? throw new AccessDeniedException();
        var item = ProjectAssignmentRequest.Create(
            db.OrganizationId,
            person.Id,
            request,
            clock.GetUtcNow()
        );
        db.AssignmentRequests.Add(item);
        return await SaveAsync(item, "projects.assignment-request.created", cancellationToken);
    }

    public async Task<ProjectAssignmentRequestItem> WithdrawAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var person =
            await FindRequesterAsync(cancellationToken) ?? throw new AccessDeniedException();
        var item = await LoadAsync(
            db.AssignmentRequests.Where(item => item.PersonId == person.Id),
            id,
            cancellationToken
        );
        item.Withdraw();
        return await SaveAsync(item, "projects.assignment-request.withdrawn", cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectAssignmentRequestItem>> ListQueueAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        return await ListAsync(db.AssignmentRequests, cancellationToken);
    }

    public async Task<ProjectAssignmentRequestItem> ApproveAsync(
        Guid id,
        ApproveProjectAssignmentRequest request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var item = await LoadAsync(db.AssignmentRequests, id, cancellationToken);
        item.EnsurePending();
        var assignment = await assignments.StageAssignmentAsync(
            request.ProjectId,
            new(item.PersonId, request.Responsibility, item.WorkDate, item.WorkDate),
            cancellationToken
        );
        item.Assign(assignment, clock.GetUtcNow());
        history.Stage("projects.assignment.created", "assignment", assignment.Id, assignment);
        var result = await SaveAsync(
            item,
            "projects.assignment-request.assigned",
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<ProjectAssignmentRequestItem> DeclineAsync(
        Guid id,
        DeclineProjectAssignmentRequest request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        var item = await LoadAsync(db.AssignmentRequests, id, cancellationToken);
        item.Decline(request.Reason, clock.GetUtcNow());
        return await SaveAsync(item, "projects.assignment-request.declined", cancellationToken);
    }

    private async Task EnsureCanManageAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                ProjectPermissions.ManageAssignments,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }

    private Task<PersonnelDirectoryEntry?> FindRequesterAsync(
        CancellationToken cancellationToken
    ) =>
        personnel.FindByUserAsync(
            Guid.Parse(actors.Current.RequireIdentifiedActor().Id!.Value),
            cancellationToken
        );

    private async Task<ProjectAssignmentRequestItem> SaveAsync(
        ProjectAssignmentRequest item,
        string action,
        CancellationToken cancellationToken
    )
    {
        var result = ToItem(item);
        try
        {
            await history.SaveAsync(
                action,
                "assignment-request",
                item.Id,
                result,
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AssignmentRequestConflictException();
        }

        return result;
    }

    private static async Task<ProjectAssignmentRequest> LoadAsync(
        IQueryable<ProjectAssignmentRequest> requests,
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await requests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new ProjectNotFoundException();

    private static async Task<ProjectAssignmentRequestItem[]> ListAsync(
        IQueryable<ProjectAssignmentRequest> items,
        CancellationToken cancellationToken
    ) =>
        (
            await items
                .AsNoTracking()
                .OrderByDescending(item => item.RequestedAt)
                .ThenByDescending(item => item.Id)
                .ToArrayAsync(cancellationToken)
        )
            .Select(ToItem)
            .ToArray();

    private static ProjectAssignmentRequestItem ToItem(ProjectAssignmentRequest item) =>
        new(
            item.Id,
            item.PersonId,
            item.WorkDate,
            item.Description,
            item.RequestedAt,
            item.Status,
            item.ProjectId,
            item.AssignmentId,
            item.DecisionNote
        );
}
