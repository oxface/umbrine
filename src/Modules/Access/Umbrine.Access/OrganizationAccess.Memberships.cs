using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed partial class OrganizationAccess
{
    public async Task<IReadOnlyList<MembershipSummary>> ListMembersAsync(
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        if (!member.CanAdminister && !member.CanManageBusinessGrants)
            throw new AccessDeniedException();

        var now = clock.GetUtcNow();
        return await (
            from entry in MembershipQueries.InOrganization(db, member.OrganizationId)
            orderby entry.DisplayName, entry.Membership.UserId
            select new MembershipSummary(
                entry.Membership.UserId,
                entry.DisplayName,
                entry.Membership.IsActiveAt(now),
                entry.Membership.CanAdminister,
                entry.Membership.CanManageBusinessGrants,
                entry.Membership.Version,
                entry.Membership.SuspensionAt
            )
        ).ToArrayAsync(cancellationToken);
    }

    public async Task SuspendMembershipAsync(
        Guid userId,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var member = await MembershipForAdministrationAsync(db, userId, cancellationToken);
        if (!member.Suspend(expectedVersion, clock.GetUtcNow()))
            return;

        await EnsureAdministrationContinuesAsync(
            db,
            member,
            member.CanAdminister,
            member.CanManageBusinessGrants,
            cancellationToken
        );
        StageMembershipChange(
            db,
            member,
            new MembershipSuspendedV1(
                member.Version,
                userId,
                member.IsActive,
                member.CanAdminister,
                member.CanManageBusinessGrants
            )
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task ScheduleMembershipSuspensionAsync(
        Guid userId,
        ScheduleMembershipSuspension request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var member = await MembershipForAdministrationAsync(db, userId, cancellationToken);
        var zoneId = await db
            .Organizations.Where(item => item.Id == member.OrganizationId)
            .Select(item => item.TimeZoneId)
            .SingleAsync(cancellationToken);
        if (zoneId != request.TimeZoneId)
            throw new AccessValidationException("membership.suspension-time-zone-changed");

        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var local = request.Date.ToDateTime(request.Time);
        if (zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local))
            throw new AccessValidationException("membership.suspension-local-time-invalid");

        DateTimeOffset cutoff;
        try
        {
            cutoff = new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
        }
        catch (ArgumentException)
        {
            throw new AccessValidationException("membership.suspension-local-time-invalid");
        }

        member.ScheduleSuspension(request.ExpectedVersion, cutoff, clock.GetUtcNow());
        await EnsureAdministrationContinuesAsync(
            db,
            member,
            member.CanAdminister,
            member.CanManageBusinessGrants,
            cancellationToken
        );
        StageMembershipChange(
            db,
            member,
            new MembershipSuspensionScheduledV1(member.Version, userId, cutoff, zoneId)
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task CancelMembershipSuspensionAsync(
        Guid userId,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var member = await MembershipForAdministrationAsync(db, userId, cancellationToken);
        var cutoff = member.CancelSuspension(expectedVersion, clock.GetUtcNow());
        StageMembershipChange(
            db,
            member,
            new MembershipSuspensionCancelledV1(member.Version, userId, cutoff)
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private Task<MembershipRow> MembershipForAdministrationAsync(
        AccessDbContext db,
        Guid userId,
        CancellationToken cancellationToken
    ) =>
        LockAdministrativeMembershipAsync(
            db,
            userId,
            authorization.RequireAdministratorAsync,
            cancellationToken
        );

    private static async Task<MembershipRow> LockAdministrativeMembershipAsync(
        AccessDbContext db,
        Guid userId,
        Func<AccessDbContext, CancellationToken, Task<MembershipRow>> requireAuthority,
        CancellationToken cancellationToken
    )
    {
        var administrator = await requireAuthority(db, cancellationToken);
        // Different targets can carry an organization's last authorities. Serialize the decision
        // before locking the actor and target in the same order as business-grant writes.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM access.organizations WHERE \"Id\" = {administrator.OrganizationId} FOR NO KEY UPDATE",
            cancellationToken
        );
        var target = await MembershipQueries.FindTargetWithActorLockAsync(
            db,
            administrator,
            userId,
            cancellationToken
        );
        await requireAuthority(db, cancellationToken);
        return target ?? throw new AccessDeniedException();
    }

    private static async Task EnsureAdministrationContinuesAsync(
        AccessDbContext db,
        MembershipRow member,
        bool removesTechnicalAdministration,
        bool removesBusinessGrantAuthority,
        CancellationToken cancellationToken
    )
    {
        if (!removesTechnicalAdministration && !removesBusinessGrantAuthority)
            return;

        var continuingMembers = db.Memberships.Where(candidate =>
            candidate.OrganizationId == member.OrganizationId
            && candidate.UserId != member.UserId
            && candidate.IsActive
            && candidate.SuspensionAt == null
        );
        if (
            removesTechnicalAdministration
            && !await continuingMembers.AnyAsync(
                candidate => candidate.CanAdminister,
                cancellationToken
            )
        )
            throw new AccessValidationException("membership.last-technical-administrator");

        if (
            removesBusinessGrantAuthority
            && !await continuingMembers.AnyAsync(
                candidate => candidate.CanManageBusinessGrants,
                cancellationToken
            )
        )
            throw new AccessValidationException("membership.last-business-grant-administrator");
    }

    private void StageMembershipChange(
        AccessDbContext db,
        MembershipRow member,
        AccessHistoryDetails details
    ) =>
        AccessAudit.Stage(db, actors.Current, clock, member.UserId, member.OrganizationId, details);
}
