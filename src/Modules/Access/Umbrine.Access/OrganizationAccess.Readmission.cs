using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed partial class OrganizationAccess
{
    public async Task ReadmitMembershipAsync(
        Guid userId,
        ReadmitMembership request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var member = await MembershipForAdministrationAsync(db, userId, cancellationToken);
        var reason = request.Reason?.Trim();
        if (reason is null || reason.Length is 0 or > 500)
            throw new AccessValidationException("membership.readmission-reason-invalid");

        var previousScheduledCutoff = member.SuspensionAt;
        var withdrawnTechnicalAdministration = member.CanAdminister;
        var withdrawnBusinessGrantAuthority = member.CanManageBusinessGrants;
        member.Readmit(request.ExpectedVersion, clock.GetUtcNow());

        await WithdrawRetainedBusinessAuthorityAsync(db, member, cancellationToken);
        StageMembershipChange(
            db,
            member,
            new MembershipReadmittedV1(
                member.Version,
                userId,
                reason,
                previousScheduledCutoff,
                withdrawnTechnicalAdministration,
                withdrawnBusinessGrantAuthority
            )
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task WithdrawRetainedBusinessAuthorityAsync(
        AccessDbContext db,
        MembershipRow member,
        CancellationToken cancellationToken
    )
    {
        var grants = await db
            .BusinessGrants.Where(grant =>
                grant.OrganizationId == member.OrganizationId
                && grant.UserId == member.UserId
                && grant.IsGranted
            )
            .ToArrayAsync(cancellationToken);
        foreach (var grant in grants)
        {
            grant.IsGranted = false;
            grant.Version++;
            AccessAudit.Stage(
                db,
                actors.Current,
                clock,
                member.UserId,
                member.OrganizationId,
                new BusinessPermissionChangedV1(
                    grant.Version,
                    member.UserId,
                    grant.Permission,
                    false
                )
            );
        }

        var roles = await (
            from assignment in db.BusinessRoleMemberships
            join role in db.BusinessRoles
                on new { assignment.OrganizationId, Id = assignment.RoleId } equals new
                {
                    role.OrganizationId,
                    role.Id,
                }
            where
                assignment.OrganizationId == member.OrganizationId
                && assignment.UserId == member.UserId
                && assignment.IsAssigned
            select new { Assignment = assignment, RoleName = role.Name }
        ).ToArrayAsync(cancellationToken);
        foreach (var role in roles)
        {
            role.Assignment.IsAssigned = false;
            role.Assignment.Version++;
            AccessAudit.Stage(
                db,
                actors.Current,
                clock,
                role.Assignment.RoleId,
                member.OrganizationId,
                new BusinessRoleMemberChangedV1(
                    role.Assignment.Version,
                    role.Assignment.RoleId,
                    role.RoleName,
                    member.UserId,
                    false
                )
            );
        }
    }
}
