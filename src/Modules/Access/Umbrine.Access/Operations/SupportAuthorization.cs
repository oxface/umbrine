using System.Text.Json;
using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;
using Umbrine.Contracts;

namespace Umbrine.Access.Operations;

internal sealed class SupportAuthorization(
    IDbContextFactory<AccessDbContext> contexts,
    IDbContextFactory<OrganizationOperationsDbContext> operations,
    AccessAuthorization authorization,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    TimeProvider clock
) : ISupportAuthorization
{
    public async Task<PagedResult<SupportSession>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await using var access = await contexts.CreateDbContextAsync(cancellationToken);
        var actor = await RequireApproverAsync(access, cancellationToken);
        await using var db = await operations.CreateDbContextAsync(cancellationToken);
        return await SupportOperations.ListSessionsAsync(
            db.SupportSessions.AsNoTracking()
                .Where(row => row.OrganizationId == actor.OrganizationId),
            page,
            clock.GetUtcNow(),
            cancellationToken
        );
    }

    public async Task<IReadOnlyList<SupportMember>> MembersAsync(
        CancellationToken cancellationToken
    )
    {
        await using var access = await contexts.CreateDbContextAsync(cancellationToken);
        var actor = await RequireApproverAsync(access, cancellationToken);
        return await (
            from member in access.Memberships.AsNoTracking().ActiveAt(clock.GetUtcNow())
            where member.OrganizationId == actor.OrganizationId
            join account in access.Accounts.AsNoTracking() on member.UserId equals account.Id
            orderby account.DisplayName, account.Id
            select new SupportMember(account.Id, account.DisplayName)
        ).ToArrayAsync(cancellationToken);
    }

    public async Task<SupportSession> ApproveAsync(
        Guid sessionId,
        ApproveSupportSession request,
        long publishedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var access = await contexts.CreateDbContextAsync(cancellationToken);
        var actor = await RequireApproverAsync(access, cancellationToken);
        var now = clock.GetUtcNow();
        if (request.PageSlug is not { Length: > 0 and <= 63 })
            throw new AccessValidationException("support.scope-invalid");

        var effectiveMember =
            await access
                .Memberships.AsNoTracking()
                .ActiveAt(now)
                .SingleOrDefaultAsync(
                    row =>
                        row.OrganizationId == actor.OrganizationId
                        && row.UserId == request.EffectiveUserId,
                    cancellationToken
                )
            ?? throw new AccessValidationException("support.scope-invalid");

        await using var db = await operations.CreateDbContextAsync(cancellationToken);
        var session = await LoadAsync(db, actor.OrganizationId, sessionId, cancellationToken);
        session.Approve(
            request,
            publishedVersion,
            actor.UserId,
            actor.ReadmissionId,
            effectiveMember.ReadmissionId,
            now
        );
        return await SaveAsync(
            db,
            session,
            now,
            "organization.support-approved",
            cancellationToken
        );
    }

    public async Task<SupportSession> RevokeAsync(
        Guid sessionId,
        RevokeSupportSession request,
        CancellationToken cancellationToken
    )
    {
        await using var access = await contexts.CreateDbContextAsync(cancellationToken);
        var actor = await RequireApproverAsync(access, cancellationToken);
        var now = clock.GetUtcNow();
        await using var db = await operations.CreateDbContextAsync(cancellationToken);
        var session = await LoadAsync(db, actor.OrganizationId, sessionId, cancellationToken);
        session.Revoke(request.ExpectedVersion, now);
        return await SaveAsync(db, session, now, "organization.support-revoked", cancellationToken);
    }

    public async Task<PagedResult<SupportPageRead>> HistoryAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await using var access = await contexts.CreateDbContextAsync(cancellationToken);
        var actor = await RequireApproverAsync(access, cancellationToken);
        await using var db = await operations.CreateDbContextAsync(cancellationToken);
        return await OperationsAudit.ListAsync(
            db,
            actor.OrganizationId,
            "operator.support-page-read",
            page,
            row => row.Details.Deserialize<SupportPageRead>()!,
            cancellationToken
        );
    }

    private async Task<MembershipRow> RequireApproverAsync(
        AccessDbContext db,
        CancellationToken cancellationToken
    )
    {
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        if (!await permissions.IsAllowedAsync(SupportPermissions.Approve, cancellationToken))
            throw new AccessDeniedException();

        return member;
    }

    private static async Task<SupportSessionRecord> LoadAsync(
        OrganizationOperationsDbContext db,
        Guid organizationId,
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await db.SupportSessions.SingleOrDefaultAsync(
            row => row.OrganizationId == organizationId && row.Id == id,
            cancellationToken
        ) ?? throw new SupportSessionNotFoundException();

    private async Task<SupportSession> SaveAsync(
        OrganizationOperationsDbContext db,
        SupportSessionRecord session,
        DateTimeOffset now,
        string action,
        CancellationToken cancellationToken
    )
    {
        var details = session.Describe(now);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        OperationsAudit.Stage(
            db,
            now,
            actors.Current,
            session.OrganizationId,
            session.Id,
            action,
            details
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new OperatorWriteConflictException();
        }

        return details;
    }
}
