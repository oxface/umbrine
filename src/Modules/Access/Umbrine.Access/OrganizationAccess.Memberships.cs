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
        var member = await authorization.RequireAdministratorAsync(db, cancellationToken);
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

    private async Task<MembershipRow> MembershipForAdministrationAsync(
        AccessDbContext db,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var administrator = await authorization.RequireAdministratorAsync(db, cancellationToken);
        var target = await MembershipQueries.FindTargetWithActorLockAsync(
            db,
            administrator,
            userId,
            cancellationToken
        );
        await authorization.RequireAdministratorAsync(db, cancellationToken);
        return target ?? throw new AccessDeniedException();
    }

    private void StageMembershipChange(
        AccessDbContext db,
        MembershipRow member,
        AccessHistoryDetails details
    ) =>
        AccessAudit.Stage(db, actors.Current, clock, member.UserId, member.OrganizationId, details);
}
