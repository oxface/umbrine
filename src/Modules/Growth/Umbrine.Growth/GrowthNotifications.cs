using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.PerformanceReviews;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth;

internal sealed class GrowthNotifications(
    PerformanceReviews.PerformanceReviews reviews,
    ObjectiveReviews.ObjectiveReviews objectives,
    GrowthDbContext db,
    TimeProvider clock
) : IMyGrowthNotifications, IGrowthNotificationEmailDelivery
{
    public async Task<PagedResult<GrowthNotification>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await CurrentAsync(cancellationToken);
        var rows = items.Skip(page.Offset).Take(page.PageSize).ToArray();
        if (rows.Length == 0)
            return new([], page.PageIndex, page.PageSize, items.Count);

        return new(
            await WithReadStateAsync(userId, rows, cancellationToken),
            page.PageIndex,
            page.PageSize,
            items.Count
        );
    }

    public async Task<IReadOnlyList<GrowthNotification>> ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await CurrentAsync(cancellationToken);
        return items.Count == 0 ? [] : await WithReadStateAsync(userId, items, cancellationToken);
    }

    private async Task<GrowthNotification[]> WithReadStateAsync(
        Guid userId,
        IReadOnlyCollection<GrowthNotification> rows,
        CancellationToken cancellationToken
    )
    {
        var receipts = await ReceiptsForAsync(userId, rows, cancellationToken);
        return rows.Select(row =>
                row with
                {
                    IsRead = receipts.GetValueOrDefault(ReceiptKey.From(row.Key))?.ReadAt != null,
                }
            )
            .ToArray();
    }

    public async Task MarkReadAsync(GrowthNotificationKey key, CancellationToken cancellationToken)
    {
        var (userId, items) = await CurrentAsync(cancellationToken);
        if (!items.Any(item => item.Key == key))
            throw new GrowthNotFoundException();

        var receiptKey = ReceiptKey.From(key);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(userId, receiptKey, cancellationToken);
        var receipt = await LoadReceiptAsync(userId, receiptKey, cancellationToken);
        receipt.MarkRead(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.Entry(receipt).State = EntityState.Detached;
    }

    public async Task DeliverAsync(
        Func<DateTimeOffset?, bool> coversActivity,
        Func<GrowthNotificationEmail, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
    {
        var (userId, pending) = await CurrentAsync(cancellationToken);
        var items = pending.Where(item => coversActivity(item.ActivityAt)).ToArray();
        if (items.Length == 0)
            return;

        var receipts = await ReceiptsForAsync(userId, items, cancellationToken);
        foreach (var item in items)
        {
            var key = ReceiptKey.From(item.Key);
            if (receipts.GetValueOrDefault(key)?.EmailedAt != null)
                continue;

            var lease = await ClaimEmailAsync(userId, key, cancellationToken);
            if (lease is null)
                continue;

            // Recheck assignment, permissions and stage before handing off to SMTP.
            var (_, current) = await CurrentAsync(cancellationToken);
            var notice = current.SingleOrDefault(row => row.Key == item.Key);
            if (notice is null)
                continue;

            var occurrence = Encoding.UTF8.GetBytes(OccurrenceKey(userId, key));
            var messageId = Convert.ToHexStringLower(SHA256.HashData(occurrence));
            if (!await send(new(messageId, notice), cancellationToken))
                continue;

            await CompleteEmailAsync(userId, key, lease.Value, cancellationToken);
        }
    }

    private async Task<(Guid UserId, IReadOnlyList<GrowthNotification> Items)> CurrentAsync(
        CancellationToken cancellationToken
    )
    {
        var (userId, preparation) = await reviews.CurrentPreparationRemindersAsync(
            cancellationToken
        );
        var assignments = await (await reviews.PendingInboxWorkAsync(cancellationToken))
            .OrderBy(item => item.DueOn == null)
            .ThenBy(item => item.DueOn)
            .ThenBy(item => item.Id)
            .ToArrayAsync(cancellationToken);

        var reminders = preparation.Select(reminder =>
        {
            var due = reminder.Item.Preparation!;
            return new GrowthNotification(
                new(
                    GrowthNotificationKind.PreparationDue,
                    reminder.Item.Id,
                    due.TargetOn.ToString("yyyyMMdd", CultureInfo.InvariantCulture)
                ),
                reminder.Item.Title,
                due.TargetOn,
                due,
                null,
                ActivityAt: reminder.ActionableAt
            );
        });
        var contributions = assignments.Select(item => new GrowthNotification(
            new(
                item.NeedsRevision
                    ? GrowthNotificationKind.AssessmentReturned
                    : GrowthNotificationKind.AssessmentAssigned,
                item.Id,
                (item.SubmissionId ?? Guid.Empty).ToString("N")
            ),
            item.DisplayName,
            item.DueOn,
            null,
            new(item.ReviewId!.Value, item.StageName),
            ActivityAt: item.ActivityAt
        ));
        var decisions = await reviews.DecisionNoticesAsync(userId, cancellationToken);
        var objectiveNotices = await objectives.CurrentNotificationsAsync(cancellationToken);
        return (userId, [.. reminders, .. contributions, .. decisions, .. objectiveNotices]);
    }

    private async Task<Dictionary<ReceiptKey, ReviewNotificationReceipt>> ReceiptsForAsync(
        Guid userId,
        IReadOnlyCollection<GrowthNotification> notices,
        CancellationToken cancellationToken
    )
    {
        var ids = notices.Select(notice => notice.Key.SubjectId).Distinct().ToArray();
        var rows = await db
            .ReviewNotificationReceipts.AsNoTracking()
            .Where(row => row.RecipientId == userId && ids.Contains(row.SubjectId))
            .ToArrayAsync(cancellationToken);
        return rows.ToDictionary(row => new ReceiptKey(row.Kind, row.SubjectId, row.Occurrence));
    }

    private async Task<Guid?> ClaimEmailAsync(
        Guid userId,
        ReceiptKey key,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(userId, key, cancellationToken);
        var receipt = await LoadReceiptAsync(userId, key, cancellationToken);
        var lease = receipt.TryClaimEmail(clock.GetUtcNow(), TimeSpan.FromMinutes(1));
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
        ReceiptKey key,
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

    private Task<int> LockAsync(Guid userId, ReceiptKey key, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({OccurrenceKey(userId, key)}, 0))",
            cancellationToken
        );

    private string OccurrenceKey(Guid userId, ReceiptKey key) =>
        $"{key.Kind}.{db.RequiredOrganization:N}.{userId:N}.{key.SubjectId:N}.{key.Occurrence}";

    private IQueryable<ReviewNotificationReceipt> ReceiptQuery(Guid userId, ReceiptKey key) =>
        db.ReviewNotificationReceipts.Where(row =>
            row.RecipientId == userId
            && row.Kind == key.Kind
            && row.SubjectId == key.SubjectId
            && row.Occurrence == key.Occurrence
        );

    private async Task<ReviewNotificationReceipt> LoadReceiptAsync(
        Guid userId,
        ReceiptKey key,
        CancellationToken cancellationToken
    ) =>
        await ReceiptQuery(userId, key).SingleOrDefaultAsync(cancellationToken)
        ?? db.ReviewNotificationReceipts.Add(
            new(db.RequiredOrganization, userId, key.Kind, key.SubjectId, key.Occurrence)
        ).Entity;

    private readonly record struct ReceiptKey(string Kind, Guid SubjectId, string Occurrence)
    {
        internal static ReceiptKey From(GrowthNotificationKey key) =>
            new(GrowthNoticeKinds.StorageKind(key.Kind), key.SubjectId, key.Occurrence);
    }
}
