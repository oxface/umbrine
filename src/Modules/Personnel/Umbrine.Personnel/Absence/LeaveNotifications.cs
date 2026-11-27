using System.Security.Cryptography;
using System.Text;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Absence;

internal sealed class LeaveNotifications(
    PersonnelAbsences absences,
    PersonnelDbContext db,
    TimeProvider clock
) : IMyLeaveNotifications, ILeaveNotificationEmailDelivery
{
    public async Task<PagedResult<LeaveNotification>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await absences.CurrentNotificationsAsync(cancellationToken);
        var rows = items.Skip(page.Offset).Take(page.PageSize).ToArray();
        return new(
            await WithReadStateAsync(userId, rows, cancellationToken),
            page.PageIndex,
            page.PageSize,
            items.Count
        );
    }

    public async Task<IReadOnlyList<LeaveNotification>> ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await absences.CurrentNotificationsAsync(cancellationToken);
        if (items.Count == 0)
            return [];

        var rows = await WithReadStateAsync(userId, items, cancellationToken);
        var keys = rows.Select(row => row.Key.AbsenceId.ToString("D")).Distinct().ToArray();
        var events = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(entry => entry.SubjectType == "absence" && keys.Contains(entry.SubjectKey))
            .Select(entry => new
            {
                entry.SubjectKey,
                entry.Action,
                Version = entry.Details.GetProperty(nameof(AbsenceDetail.Version)).GetInt64(),
                entry.OccurredAt,
            })
            .ToArrayAsync(cancellationToken);
        var recordedAt = events
            .GroupBy(entry => (entry.SubjectKey, entry.Version))
            .ToDictionary(
                group => group.Key,
                group => (DateTimeOffset?)group.Max(entry => entry.OccurredAt)
            );
        var coverageAssignedAt = events
            .Where(entry => entry.Action == "absence.coverer-changed")
            .GroupBy(entry => entry.SubjectKey)
            .SelectMany(group =>
                group
                    .OrderBy(entry => entry.Version)
                    .Select(
                        (entry, index) =>
                            (Key: (entry.SubjectKey, Occurrence: 2L + index), entry.OccurredAt)
                    )
            )
            .ToDictionary(entry => entry.Key, entry => (DateTimeOffset?)entry.OccurredAt);

        return rows.Select(row =>
            {
                var key = (row.Key.AbsenceId.ToString("D"), row.Key.Occurrence);
                var timestamp =
                    row.Key.Kind == LeaveNotificationKind.CoverageRequested
                    && row.Key.Occurrence > 1
                        ? coverageAssignedAt.GetValueOrDefault(key)
                        : recordedAt.GetValueOrDefault(key);
                return row with { ActivityAt = timestamp };
            })
            .ToArray();
    }

    private async Task<LeaveNotification[]> WithReadStateAsync(
        Guid userId,
        IReadOnlyCollection<LeaveNotification> rows,
        CancellationToken cancellationToken
    )
    {
        var receipts = await ReceiptsForAsync(userId, rows, cancellationToken);
        return rows.Select(row =>
                row with
                {
                    IsRead = receipts.GetValueOrDefault(row.Key)?.ReadAt != null,
                }
            )
            .ToArray();
    }

    public async Task MarkReadAsync(LeaveNotificationKey key, CancellationToken cancellationToken)
    {
        var (userId, items) = await absences.CurrentNotificationsAsync(
            cancellationToken,
            key.AbsenceId
        );
        if (!items.Any(item => item.Key == key))
            throw new AbsenceNotFoundException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(userId, key, cancellationToken);
        var receipt = await LoadReceiptAsync(userId, key, cancellationToken);
        receipt.MarkRead(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.Entry(receipt).State = EntityState.Detached;
    }

    public async Task DeliverAsync(
        Func<string, LeaveNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await absences.CurrentNotificationsAsync(cancellationToken);
        var receipts = await ReceiptsForAsync(userId, items, cancellationToken);
        foreach (var item in items)
        {
            if (receipts.GetValueOrDefault(item.Key)?.EmailedAt != null)
                continue;

            var lease = await ClaimEmailAsync(userId, item.Key, cancellationToken);
            if (lease is null)
                continue;

            var (_, current) = await absences.CurrentNotificationsAsync(
                cancellationToken,
                item.Key.AbsenceId
            );
            var notice = current.SingleOrDefault(row => row.Key == item.Key);
            if (notice is null)
                continue;

            var messageId = Convert.ToHexStringLower(
                SHA256.HashData(Encoding.UTF8.GetBytes(DeliveryKey(userId, item.Key)))
            );
            if (await send(messageId, notice, cancellationToken))
                await CompleteEmailAsync(userId, item.Key, lease.Value, cancellationToken);
        }
    }

    private async Task<Dictionary<LeaveNotificationKey, LeaveNotificationReceipt>> ReceiptsForAsync(
        Guid userId,
        IReadOnlyCollection<LeaveNotification> notices,
        CancellationToken cancellationToken
    )
    {
        if (notices.Count == 0)
            return [];

        var ids = notices.Select(notice => notice.Key.AbsenceId).Distinct().ToArray();
        var rows = await db
            .LeaveNotificationReceipts.AsNoTracking()
            .Where(row => row.RecipientId == userId && ids.Contains(row.AbsenceId))
            .ToArrayAsync(cancellationToken);
        return rows.ToDictionary(row => row.Key);
    }

    private async Task<Guid?> ClaimEmailAsync(
        Guid userId,
        LeaveNotificationKey key,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(userId, key, cancellationToken);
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
        LeaveNotificationKey key,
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
        Guid userId,
        LeaveNotificationKey key,
        CancellationToken cancellationToken
    ) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({DeliveryKey(userId, key)}, 0))",
            cancellationToken
        );

    private string DeliveryKey(Guid userId, LeaveNotificationKey key) =>
        FormattableString.Invariant(
            $"leave.{db.RequiredOrganization:N}.{userId:N}.{key.AbsenceId:N}.{key.Kind}.{key.Occurrence}"
        );

    private IQueryable<LeaveNotificationReceipt> ReceiptQuery(
        Guid userId,
        LeaveNotificationKey key
    ) =>
        db.LeaveNotificationReceipts.Where(row =>
            row.RecipientId == userId
            && row.AbsenceId == key.AbsenceId
            && row.Kind == key.Kind
            && row.Occurrence == key.Occurrence
        );

    private async Task<LeaveNotificationReceipt> LoadReceiptAsync(
        Guid userId,
        LeaveNotificationKey key,
        CancellationToken cancellationToken
    ) =>
        await ReceiptQuery(userId, key).SingleOrDefaultAsync(cancellationToken)
        ?? db.LeaveNotificationReceipts.Add(
            new(db.RequiredOrganization, userId, key.AbsenceId, key.Kind, key.Occurrence)
        ).Entity;
}
