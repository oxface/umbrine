using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed class ReviewPreparationNotifications(
    PerformanceReviews reviews,
    GrowthDbContext db,
    TimeProvider clock
) : IMyReviewPreparationNotifications, IReviewPreparationEmailDelivery
{
    public async Task<PagedResult<ReviewPreparationNotification>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await reviews.CurrentPreparationRemindersAsync(cancellationToken);
        var rows = items.Skip(page.Offset).Take(page.PageSize).ToArray();
        if (rows.Length == 0)
            return new([], page.PageIndex, page.PageSize, items.Count);

        var ids = rows.Select(x => x.Id).ToArray();
        var read = await db
            .ReviewPreparationReceipts.AsNoTracking()
            .Where(x => x.RecipientId == userId && ids.Contains(x.PersonId) && x.ReadAt != null)
            .Select(x => new { x.PersonId, x.TargetOn })
            .ToArrayAsync(cancellationToken);
        var readKeys = read.Select(x => (x.PersonId, x.TargetOn)).ToHashSet();

        var notifications = rows.Select(x => new ReviewPreparationNotification(
                x.Id,
                x.Title,
                x.Preparation!,
                readKeys.Contains((x.Id, x.Preparation!.TargetOn))
            ))
            .ToArray();
        return new(notifications, page.PageIndex, page.PageSize, items.Count);
    }

    public async Task MarkReadAsync(
        ReadReviewPreparationNotification notification,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await reviews.CurrentPreparationRemindersAsync(cancellationToken);
        if (!items.Any(x => Matches(x, notification)))
            throw new GrowthNotFoundException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(userId, notification, cancellationToken);
        var receipt =
            await FindReceiptAsync(userId, notification, cancellationToken)
            ?? AddReceipt(userId, notification);

        receipt.MarkRead(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        db.Entry(receipt).State = EntityState.Detached;
    }

    public async Task DeliverAsync(
        Func<ReviewPreparationEmail, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await reviews.CurrentPreparationRemindersAsync(cancellationToken);
        if (items.Count == 0)
            return;

        var ids = items.Select(x => x.Id).ToArray();
        var sent = await db
            .ReviewPreparationReceipts.AsNoTracking()
            .Where(x => x.RecipientId == userId && ids.Contains(x.PersonId) && x.EmailedAt != null)
            .Select(x => new { x.PersonId, x.TargetOn })
            .ToArrayAsync(cancellationToken);
        var sentKeys = sent.Select(x => (x.PersonId, x.TargetOn)).ToHashSet();

        foreach (var item in items)
        {
            var key = new ReadReviewPreparationNotification(item.Id, item.Preparation!.TargetOn);
            if (sentKeys.Contains((key.PersonId, key.TargetOn)))
                continue;

            var lease = await ClaimEmailAsync(userId, key, cancellationToken);
            if (lease is null)
                continue;

            // Recheck admission and current work after claiming delivery.
            var (_, current) = await reviews.CurrentPreparationRemindersAsync(cancellationToken);
            var due = current.SingleOrDefault(x => Matches(x, key));
            if (due is null)
                continue;

            var message = new ReviewPreparationEmail(
                MessageId(userId, key),
                due.Preparation!.PersonSlug,
                key.TargetOn
            );
            if (!await send(message, cancellationToken))
                return;

            var sentAt = clock.GetUtcNow();
            await db
                .ReviewPreparationReceipts.Where(x =>
                    x.RecipientId == userId
                    && x.PersonId == key.PersonId
                    && x.TargetOn == key.TargetOn
                    && x.EmailLeaseId == lease
                )
                .ExecuteUpdateAsync(
                    update =>
                        update
                            .SetProperty(x => x.EmailedAt, sentAt)
                            .SetProperty(x => x.EmailLeaseId, (Guid?)null)
                            .SetProperty(x => x.EmailLeaseUntil, (DateTimeOffset?)null),
                    cancellationToken
                );
        }
    }

    private async Task<Guid?> ClaimEmailAsync(
        Guid userId,
        ReadReviewPreparationNotification key,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAsync(userId, key, cancellationToken);
        var receipt =
            await FindReceiptAsync(userId, key, cancellationToken) ?? AddReceipt(userId, key);
        var lease = receipt.TryClaimEmail(clock.GetUtcNow(), TimeSpan.FromMinutes(1));
        if (lease is not null)
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        db.Entry(receipt).State = EntityState.Detached;
        return lease;
    }

    private Task<int> LockAsync(
        Guid userId,
        ReadReviewPreparationNotification key,
        CancellationToken cancellationToken
    ) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({OccurrenceKey(userId, key)}, 0))",
            cancellationToken
        );

    private string MessageId(Guid userId, ReadReviewPreparationNotification key)
    {
        var occurrence = Encoding.UTF8.GetBytes(OccurrenceKey(userId, key));
        return Convert.ToHexStringLower(SHA256.HashData(occurrence));
    }

    private string OccurrenceKey(Guid userId, ReadReviewPreparationNotification key) =>
        FormattableString.Invariant(
            $"review-preparation.{db.RequiredOrganization:N}.{userId:N}.{key.PersonId:N}.{key.TargetOn:yyyyMMdd}"
        );

    private Task<ReviewPreparationReceipt?> FindReceiptAsync(
        Guid userId,
        ReadReviewPreparationNotification key,
        CancellationToken cancellationToken
    ) =>
        db.ReviewPreparationReceipts.SingleOrDefaultAsync(
            x =>
                x.RecipientId == userId && x.PersonId == key.PersonId && x.TargetOn == key.TargetOn,
            cancellationToken
        );

    private ReviewPreparationReceipt AddReceipt(
        Guid userId,
        ReadReviewPreparationNotification key
    ) =>
        db
            .ReviewPreparationReceipts.Add(
                new(db.RequiredOrganization, userId, key.PersonId, key.TargetOn)
            )
            .Entity;

    private static bool Matches(GrowthInboxItem item, ReadReviewPreparationNotification key) =>
        item.Id == key.PersonId && item.Preparation?.TargetOn == key.TargetOn;
}
