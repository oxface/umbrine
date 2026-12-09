using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Notifications;

/// <summary>Persists read state and coordinates email attempts after the owning workflow admits the recipient.</summary>
internal sealed class WorkflowNotificationReceipts(PersonnelDbContext db, TimeProvider clock)
{
    internal async Task<HashSet<WorkflowNotificationKey>> ReadKeysAsync(
        Guid userId,
        IEnumerable<WorkflowNotificationKey> keys,
        CancellationToken cancellationToken
    )
    {
        var receipts = await FindReceiptsAsync(userId, keys, cancellationToken);
        return receipts.Where(item => item.ReadAt != null).Select(item => item.Key).ToHashSet();
    }

    internal async Task MarkReadAsync(
        string source,
        Guid userId,
        WorkflowNotificationKey key,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(source, userId, key, cancellationToken);
        var receipt = await LoadReceiptAsync(userId, key, cancellationToken);
        receipt.MarkRead(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.Entry(receipt).State = EntityState.Detached;
    }

    /// <summary>Rechecks each notice immediately before SMTP, one attempt at a time per recipient and occurrence.</summary>
    /// <remarks>Only notices the host's email target covers are read, claimed or sent; the rest stay in-app.</remarks>
    internal async Task DeliverAsync<T>(
        string source,
        Guid userId,
        IReadOnlyList<T> notices,
        Func<T, bool> isCovered,
        Func<T, WorkflowNotificationKey> selectKey,
        Func<T, CancellationToken, Task<T?>> findCurrent,
        Func<string, T, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
        where T : class
    {
        notices = notices.Where(isCovered).ToArray();
        var receipts = await FindReceiptsAsync(
            userId,
            notices.Select(selectKey),
            cancellationToken
        );
        var delivered = receipts
            .Where(item => item.EmailedAt != null)
            .Select(item => item.Key)
            .ToHashSet();
        foreach (var item in notices)
        {
            var key = selectKey(item);
            if (delivered.Contains(key))
                continue;

            var lease = await ClaimEmailAsync(source, userId, key, cancellationToken);
            if (lease is null)
                continue;

            var notice = await findCurrent(item, cancellationToken);
            if (notice is null)
                continue;

            var messageId = Convert.ToHexStringLower(
                SHA256.HashData(Encoding.UTF8.GetBytes(DeliveryKey(source, userId, key)))
            );
            if (await send(messageId, notice, cancellationToken))
                await CompleteEmailAsync(userId, key, lease.Value, cancellationToken);
        }
    }

    private async Task<WorkflowNotificationReceipt[]> FindReceiptsAsync(
        Guid userId,
        IEnumerable<WorkflowNotificationKey> keys,
        CancellationToken cancellationToken
    )
    {
        var ids = keys.Select(key => key.SubjectId).Distinct().ToArray();
        if (ids.Length == 0)
            return [];

        return await db
            .WorkflowNotificationReceipts.AsNoTracking()
            .Where(row => row.RecipientId == userId && ids.Contains(row.SubjectId))
            .ToArrayAsync(cancellationToken);
    }

    private async Task<Guid?> ClaimEmailAsync(
        string source,
        Guid userId,
        WorkflowNotificationKey key,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(source, userId, key, cancellationToken);
        var receipt = await LoadReceiptAsync(userId, key, cancellationToken);
        var lease = receipt.TryClaimEmail(clock.GetUtcNow());
        if (lease is not null)
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.Entry(receipt).State = EntityState.Detached;
        return lease;
    }

    private Task<int> CompleteEmailAsync(
        Guid userId,
        WorkflowNotificationKey key,
        Guid leaseId,
        CancellationToken cancellationToken
    )
    {
        var sentAt = clock.GetUtcNow();
        return ReceiptQuery(userId, key)
            .Where(row => row.EmailLeaseId == leaseId)
            .ExecuteUpdateAsync(
                update =>
                    update
                        .SetProperty(row => row.EmailedAt, sentAt)
                        .SetProperty(row => row.EmailLeaseId, (Guid?)null)
                        .SetProperty(row => row.EmailLeaseUntil, (DateTimeOffset?)null),
                cancellationToken
            );
    }

    private Task<int> LockAsync(
        string source,
        Guid userId,
        WorkflowNotificationKey key,
        CancellationToken cancellationToken
    ) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({DeliveryKey(source, userId, key)}, 0))",
            cancellationToken
        );

    private string DeliveryKey(string source, Guid userId, WorkflowNotificationKey key) =>
        FormattableString.Invariant(
            $"{source}.{db.RequiredOrganization:N}.{userId:N}.{key.SubjectId:N}.{key.Kind}.{key.Occurrence}"
        );

    private IQueryable<WorkflowNotificationReceipt> ReceiptQuery(
        Guid userId,
        WorkflowNotificationKey key
    ) =>
        db.WorkflowNotificationReceipts.Where(row =>
            row.RecipientId == userId
            && row.SubjectId == key.SubjectId
            && row.Kind == key.Kind
            && row.Occurrence == key.Occurrence
        );

    private async Task<WorkflowNotificationReceipt> LoadReceiptAsync(
        Guid userId,
        WorkflowNotificationKey key,
        CancellationToken cancellationToken
    ) =>
        await ReceiptQuery(userId, key).SingleOrDefaultAsync(cancellationToken)
        ?? db.WorkflowNotificationReceipts.Add(
            new(db.RequiredOrganization, userId, key.SubjectId, key.Kind, key.Occurrence)
        ).Entity;
}
