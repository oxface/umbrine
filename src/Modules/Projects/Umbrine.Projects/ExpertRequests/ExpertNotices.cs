using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.ExpertRequests;

[WorkflowNoticeKinds(typeof(ExpertNoticeKinds))]
internal sealed class ExpertNotices(
    ProjectsDbContext db,
    IExpertInvitations invitations,
    IActorContextAccessor actors,
    IBusinessPermissions permissions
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

        var pending = await invitations.ListPendingAsync(cancellationToken);
        var notices = pending
            .Select(item => new WorkflowNotice(
                new(ExpertNoticeKinds.Invited, item.Id),
                DateTimeOffset.FromUnixTimeMilliseconds(
                    long.Parse(
                        item.Id.ToString("N").AsSpan(0, 12),
                        System.Globalization.NumberStyles.HexNumber,
                        System.Globalization.CultureInfo.InvariantCulture
                    )
                ),
                WorkflowNoticePortal.Employee,
                $"/inbox?expert={item.Id:D}",
                item.Title
            ))
            .ToList();

        if (
            !await permissions.IsAllowedAsync(
                ProjectPermissions.ManageExpertRequests,
                cancellationToken
            )
        )
            return notices;

        var responses = await (
            from request in db.ExpertRequests.AsNoTracking()
            join invitation in db.ExpertInvitations.AsNoTracking()
                on new { request.OrganizationId, RequestId = request.Id } equals new
                {
                    invitation.OrganizationId,
                    invitation.RequestId,
                }
            where request.RequesterUserId == userId && invitation.RespondedAt.HasValue
            select new
            {
                request.Id,
                request.Title,
                InvitationId = invitation.Id,
                invitation.Status,
                invitation.RespondedAt,
            }
        ).ToArrayAsync(cancellationToken);

        notices.AddRange(
            responses.Select(response => new WorkflowNotice(
                new(
                    response.Status == ExpertInvitationStatus.Accepted
                        ? ExpertNoticeKinds.Accepted
                        : ExpertNoticeKinds.Declined,
                    response.InvitationId
                ),
                response.RespondedAt!.Value,
                WorkflowNoticePortal.Projects,
                $"/expert-requests/{response.Id:D}",
                response.Title
            ))
        );
        return notices;
    }
}
