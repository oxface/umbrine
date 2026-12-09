using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.AssignmentRequests;

[WorkflowNoticeKinds(typeof(AssignmentRequestNoticeKinds))]
internal sealed class AssignmentRequestNotices(
    ProjectsDbContext db,
    IActorContextAccessor actors,
    IBusinessPermissions permissions,
    IPersonnelDirectory people
) : IWorkflowNoticeSource
{
    public async Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        if (
            actors.Current.RequireIdentifiedActor() is not { Kind: ActorKind.Human } actor
            || !Guid.TryParseExact(actor.Id!.Value, "D", out var userId)
        )
            return [];

        var person = await people.FindByUserAsync(userId, cancellationToken);
        var notices = new List<WorkflowNotice>();
        if (person is not null)
        {
            var decided = await db
                .AssignmentRequests.AsNoTracking()
                .Where(row => row.PersonId == person.Id && row.DecidedAt != null)
                .Select(row => new
                {
                    row.Id,
                    row.WorkDate,
                    row.Status,
                    row.DecidedAt,
                })
                .ToArrayAsync(cancellationToken);
            notices.AddRange(
                decided.Select(row => new WorkflowNotice(
                    new(
                        row.Status == AssignmentRequestStatus.Assigned
                            ? AssignmentRequestNoticeKinds.Approved
                            : AssignmentRequestNoticeKinds.Declined,
                        row.Id
                    ),
                    row.DecidedAt!.Value,
                    WorkflowNoticePortal.Employee,
                    $"/time-reporting?section=assignment-requests#assignment-{row.Id:D}",
                    FormattableString.Invariant($"{row.WorkDate:yyyy-MM-dd}")
                ))
            );
        }

        if (
            !await permissions.IsAllowedAsync(
                ProjectPermissions.ManageAssignments,
                cancellationToken
            )
        )
            return notices;

        var pending = await db
            .AssignmentRequests.AsNoTracking()
            .Where(row => row.Status == AssignmentRequestStatus.Pending)
            .Select(row => new
            {
                row.Id,
                row.PersonId,
                row.WorkDate,
                row.RequestedAt,
            })
            .ToArrayAsync(cancellationToken);
        notices.AddRange(
            pending
                .Where(row => row.PersonId != person?.Id)
                .Select(row => new WorkflowNotice(
                    new(AssignmentRequestNoticeKinds.Requested, row.Id),
                    row.RequestedAt,
                    WorkflowNoticePortal.Projects,
                    $"/assignment-requests?request={row.Id:D}",
                    FormattableString.Invariant($"{row.WorkDate:yyyy-MM-dd}")
                ))
        );
        return notices;
    }
}
