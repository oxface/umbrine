using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Workflows;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Hiring.Interviews;

/// <summary>Admits only the current active human's explicit session grants; a Personnel relink never transfers a grant.</summary>
internal sealed class InterviewSessionAccess(
    HiringDbContext db,
    CandidateAuthorization authorization,
    IOrganizationMemberDirectory members,
    IPersonnelDirectory people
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

    /// <summary>Finds a visible session without reading its content into the change tracker.</summary>
    internal async Task<Guid> GetIdAsync(string slug, CancellationToken cancellationToken)
    {
        var personIds = await SharedPersonIdsAsync(cancellationToken);
        return await InterviewSessionQueries
            .Visible(db, CurrentUserId, personIds)
            .Where(x => x.Slug == slug)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InterviewSessionNotFoundException();
    }

    internal async Task<bool> CanManageAsync(
        InterviewSession session,
        CancellationToken cancellationToken
    )
    {
        if (session.OwnerId != CurrentUserId)
            return false;
        var authority = await authorization.GetConsiderationAccessAsync(cancellationToken);
        if (!authority.CanMaintain)
            return false;
        return await db.Considerations.AnyAsync(
            x =>
                x.Id == session.ConsiderationId
                && (x.OwnerId == CurrentUserId || authority.CanViewAll),
            cancellationToken
        );
    }

    internal async Task<bool> CanReturnToWorkflowAsync(
        InterviewSession session,
        CancellationToken cancellationToken
    )
    {
        if (
            session.ActivityKey == 0
            || !(await authorization.GetConsiderationAccessAsync(cancellationToken)).CanView
        )
            return false;

        return await db.Set<HiringPipelineCase>()
            .AnyAsync(
                row =>
                    row.ConsiderationId == session.ConsiderationId
                    && row.Assessments.Any(assignment =>
                        assignment.SessionId == session.Id
                        && assignment.StagePosition == row.StagePosition
                        && assignment.AssessorIds.Contains(CurrentUserId)
                    ),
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
