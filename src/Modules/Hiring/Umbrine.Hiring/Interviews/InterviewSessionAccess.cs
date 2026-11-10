using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Hiring.Interviews;

/// <summary>Admits only the current active human's explicit session grants; a Personnel relink never transfers a grant.</summary>
internal sealed class InterviewSessionAccess(
    HiringDbContext db,
    CandidateAuthorization authorization,
    IOrganizationMemberDirectory members,
    IPersonnelDirectory people,
    IBusinessPermissions permissions
)
{
    internal Guid CurrentUserId => authorization.CurrentUserId;

    internal async Task EnsureActiveMemberAsync(CancellationToken cancellationToken)
    {
        if (await members.FindAsync(CurrentUserId, cancellationToken) is not { IsActive: true })
            throw new AccessDeniedException();
    }

    internal async Task<Guid[]> SharedPersonIdsAsync(CancellationToken cancellationToken)
    {
        await EnsureActiveMemberAsync(cancellationToken);
        return (await people.ListAsync(cancellationToken))
            .Where(x => x.IsAvailable && x.UserId == CurrentUserId)
            .Select(x => x.Id)
            .ToArray();
    }

    internal async Task<InterviewSession> GetAsync(string slug, CancellationToken cancellationToken)
    {
        var personIds = await SharedPersonIdsAsync(cancellationToken);
        return await InterviewSessionQueries
                .Visible(db, CurrentUserId, personIds)
                .AsSplitQuery()
                .SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
            ?? throw new InterviewSessionNotFoundException();
    }

    internal async Task<bool> CanManageAsync(
        InterviewSession session,
        CancellationToken cancellationToken
    )
    {
        if (
            session.OwnerId != CurrentUserId
            || !await permissions.IsAllowedAsync(
                ConsiderationPermissions.Maintain,
                cancellationToken
            )
            || !(
                await permissions.IsAllowedAsync(CandidatePermissions.View, cancellationToken)
                || await permissions.IsAllowedAsync(
                    CandidatePermissions.Maintain,
                    cancellationToken
                )
            )
        )
            return false;
        var canViewAll = await authorization.CanViewAllConsiderationsAsync(cancellationToken);
        return await db.Considerations.AnyAsync(
            x => x.Id == session.ConsiderationId && (x.OwnerId == CurrentUserId || canViewAll),
            cancellationToken
        );
    }

    internal async Task<IReadOnlyDictionary<Guid, Guid>> ShareableAccountsAsync(
        CancellationToken cancellationToken
    ) =>
        (await people.ListAsync(cancellationToken))
            .Where(x => x.IsAvailable && x.UserId is not null)
            .ToDictionary(x => x.Id, x => x.UserId!.Value);
}
