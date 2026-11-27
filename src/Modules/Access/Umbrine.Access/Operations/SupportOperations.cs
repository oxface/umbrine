using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;

namespace Umbrine.Access.Operations;

internal sealed class SupportOperations(
    IDbContextFactory<OrganizationOperationsDbContext> contexts,
    TimeProvider clock
) : ISupportOperations
{
    public async Task<PagedResult<SupportSession>> ListAsync(
        Guid organizationId,
        WorkforceOperator staff,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await ListSessionsAsync(
            Owned(db, organizationId, staff),
            page,
            clock.GetUtcNow(),
            cancellationToken
        );
    }

    public async Task<SupportSession> RequestAsync(
        Guid organizationId,
        WorkforceOperator staff,
        RequestSupportSession request,
        CancellationToken cancellationToken
    )
    {
        if (
            request.Reason?.Trim() is not { Length: > 0 and <= 500 } reason
            || reason.Contains('\0')
        )
            throw new AccessValidationException("operator.reason-required");

        var now = clock.GetUtcNow();
        var session = new SupportSessionRecord
        {
            Id = Guid.CreateVersion7(now),
            OrganizationId = organizationId,
            StaffIssuer = staff.Issuer,
            StaffSubject = staff.Subject,
            OperatorName = staff.Name,
            Reason = reason,
            RequestedAt = now,
        };
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // The workforce login can insert requests but has no grant on approval columns.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO access.support_sessions
                ("Id", "OrganizationId", "StaffIssuer", "StaffSubject", "OperatorName", "Reason", "RequestedAt", "Version")
            VALUES ({session.Id}, {organizationId}, {staff.Issuer}, {staff.Subject}, {staff.Name}, {reason}, {now}, {session.Version})
            """,
            cancellationToken
        );
        OperationsAudit.Stage(
            db,
            now,
            OperationsAudit.StaffActor(staff),
            organizationId,
            session.Id,
            "operator.support-requested",
            new { staff.Name, session.Reason }
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return session.Describe(now);
    }

    public async Task<SupportPage> ReadAsync(
        Guid organizationId,
        Guid sessionId,
        WorkforceOperator staff,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var session = await Owned(db, organizationId, staff)
            .SingleOrDefaultAsync(row => row.Id == sessionId, cancellationToken);
        var now = clock.GetUtcNow();
        if (session is null || session.StatusAt(now) != SupportSessionStatus.Approved)
            throw new SupportSessionNotFoundException();

        // The Handbook module supplies the only content projection available to this login.
        var page =
            await db
                .Database.SqlQuery<SupportPage>(
                    $"SELECT * FROM handbook.read_support_page({organizationId}, {sessionId}, {staff.Issuer}, {staff.Subject})"
                )
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new SupportSessionNotFoundException();
        OperationsAudit.Stage(
            db,
            now,
            OperationsAudit.StaffActor(staff),
            organizationId,
            sessionId,
            "operator.support-page-read",
            new SupportPageRead(
                now,
                staff.Name,
                session.EffectiveUserId!.Value,
                session.ApprovedBy!.Value,
                session.PageSlug!,
                page.Version
            )
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return page;
    }

    private static IQueryable<SupportSessionRecord> Owned(
        OrganizationOperationsDbContext db,
        Guid organizationId,
        WorkforceOperator staff
    ) =>
        db
            .SupportSessions.AsNoTracking()
            .Where(row =>
                row.OrganizationId == organizationId
                && row.StaffIssuer == staff.Issuer
                && row.StaffSubject == staff.Subject
            );

    internal static async Task<PagedResult<SupportSession>> ListSessionsAsync(
        IQueryable<SupportSessionRecord> query,
        PageRequest page,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var rows = await query
            .OrderByDescending(row => row.RequestedAt)
            .ThenByDescending(row => row.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(row => row.Describe(now)).ToArray(),
            page.PageIndex,
            page.PageSize,
            await query.CountAsync(cancellationToken)
        );
    }
}
