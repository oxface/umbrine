using Microsoft.EntityFrameworkCore;
using Umbrine.Projects.Contracts;

namespace Umbrine.Projects.ExpertRequests;

internal sealed partial class ExpertRequestOperations
{
    public async Task<IReadOnlyList<ExpertInboxItem>> ListPendingAsync(
        CancellationToken cancellationToken
    )
    {
        var user = UserId();
        var person = await people.FindByUserAsync(user, cancellationToken);
        if (person is null)
            return [];

        var today = await OpportunityTodayAsync(cancellationToken);
        return await (
            from invite in db.ExpertInvitations.AsNoTracking()
            join item in db.ExpertRequests.AsNoTracking()
                on new { invite.OrganizationId, invite.RequestId } equals new
                {
                    item.OrganizationId,
                    RequestId = item.Id,
                }
            where
                invite.UserId == user
                && invite.PersonId == person.Id
                && !item.IsCancelled
                && invite.Status == ExpertInvitationStatus.Pending
                && item.Window.EndsOn >= today
            orderby item.Window.StartsOn, invite.Id
            select new ExpertInboxItem(
                invite.Id,
                item.Title,
                item.RequesterName,
                item.Window.StartsOn,
                item.Window.EndsOn!.Value
            )
        ).ToArrayAsync(cancellationToken);
    }

    public async Task<ExpertInvitationDetail> GetInvitationAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var (item, invite) = await LoadInvitationAsync(id, cancellationToken);
        return InvitationDetail(item, invite);
    }

    public async Task<ExpertInvitationDetail> AnswerAsync(
        Guid id,
        AnswerExpertInvitation request,
        CancellationToken cancellationToken
    )
    {
        var (item, invite) = await LoadInvitationAsync(id, cancellationToken);
        item.Answer(invite, request.Decision, clock.GetUtcNow());
        await RecordChangeAsync(
            "projects.expert-request.answered",
            item.Id,
            new
            {
                InvitationId = id,
                invite.PersonId,
                invite.Status,
            },
            cancellationToken
        );

        return InvitationDetail(item, invite);
    }

    private async Task<(ExpertRequest Item, ExpertInvitation Invite)> LoadInvitationAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var user = UserId();
        var person = await people.FindByUserAsync(user, cancellationToken)
            ?? throw new ProjectNotFoundException();
        var item = await db
            .ExpertRequests.Include(item => item.Invitations.Where(invite => invite.Id == id))
            .SingleOrDefaultAsync(
                item =>
                    item.Invitations.Any(invite =>
                        invite.Id == id && invite.UserId == user && invite.PersonId == person.Id
                    ),
                cancellationToken
            )
            ?? throw new ProjectNotFoundException();

        // A pending invitation whose window ended is hidden from its recipient; the row stays.
        var invite = item.GetInvitation(id);
        if (item.IsExpired(invite, await OpportunityTodayAsync(cancellationToken)))
            throw new ProjectNotFoundException();

        return (item, invite);
    }

    private static ExpertInvitationDetail InvitationDetail(
        ExpertRequest item,
        ExpertInvitation invite
    ) =>
        new(
            invite.Id,
            item.Title,
            item.Description,
            item.RequesterName,
            item.Window.StartsOn,
            item.Window.EndsOn!.Value,
            item.IsCancelled,
            invite.Status,
            item.GetCriteria(),
            item.GetExpectedEffort()
        );
}
