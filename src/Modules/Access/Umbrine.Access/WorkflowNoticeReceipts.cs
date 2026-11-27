using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class WorkflowNoticeReceipts(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization,
    TimeProvider clock
) : IWorkflowNoticeReceipts
{
    public async Task<IReadOnlyList<WorkflowNoticeReceipt>> ListCurrentAsync(
        IReadOnlyCollection<Guid> subjectIds,
        CancellationToken cancellationToken
    )
    {
        if (subjectIds.Count == 0)
            return [];

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        var rows = await db.Set<WorkflowNoticeReceiptRow>()
            .Where(row =>
                row.OrganizationId == member.OrganizationId
                && row.UserId == member.UserId
                && subjectIds.Contains(row.SubjectId)
            )
            .ToArrayAsync(cancellationToken);

        return rows.Select(row => new WorkflowNoticeReceipt(
                new(row.Kind, row.SubjectId, row.Occurrence),
                row.ReadAt.HasValue,
                row.EmailedAt.HasValue
            ))
            .ToArray();
    }

    public async Task MarkReadAsync(WorkflowNoticeKey key, CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO access.workflow_notice_receipts ("OrganizationId", "UserId", "SubjectId", "Kind", "Occurrence", "ReadAt")
            VALUES ({member.OrganizationId}, {member.UserId}, {key.SubjectId}, {key.Kind}, {key.Occurrence}, {clock.GetUtcNow()})
            ON CONFLICT ("OrganizationId", "UserId", "SubjectId", "Kind", "Occurrence")
            DO UPDATE SET "ReadAt" = EXCLUDED."ReadAt" WHERE workflow_notice_receipts."ReadAt" IS NULL
            """,
            cancellationToken
        );
    }

    public async Task<Guid?> ClaimEmailAsync(
        WorkflowNoticeKey key,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        var lease = Guid.NewGuid();
        var now = clock.GetUtcNow();
        var affected = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO access.workflow_notice_receipts ("OrganizationId", "UserId", "SubjectId", "Kind", "Occurrence", "LeaseId", "LeaseUntil")
            VALUES ({member.OrganizationId}, {member.UserId}, {key.SubjectId}, {key.Kind}, {key.Occurrence}, {lease}, {now.AddMinutes(
                5
            )})
            ON CONFLICT ("OrganizationId", "UserId", "SubjectId", "Kind", "Occurrence")
            DO UPDATE SET "LeaseId" = EXCLUDED."LeaseId", "LeaseUntil" = EXCLUDED."LeaseUntil"
            WHERE workflow_notice_receipts."EmailedAt" IS NULL
              AND (workflow_notice_receipts."LeaseUntil" IS NULL OR workflow_notice_receipts."LeaseUntil" <= {now})
            """,
            cancellationToken
        );

        return affected == 1 ? lease : null;
    }

    public async Task CompleteEmailAsync(
        WorkflowNoticeKey key,
        Guid lease,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        var sentAt = clock.GetUtcNow();
        await db.Set<WorkflowNoticeReceiptRow>()
            .Where(row =>
                row.OrganizationId == member.OrganizationId
                && row.UserId == member.UserId
                && row.SubjectId == key.SubjectId
                && row.Kind == key.Kind
                && row.Occurrence == key.Occurrence
                && row.LeaseId == lease
            )
            .ExecuteUpdateAsync(
                update =>
                    update
                        .SetProperty(row => row.EmailedAt, sentAt)
                        .SetProperty(row => row.LeaseId, (Guid?)null)
                        .SetProperty(row => row.LeaseUntil, (DateTimeOffset?)null),
                cancellationToken
            );
    }
}
