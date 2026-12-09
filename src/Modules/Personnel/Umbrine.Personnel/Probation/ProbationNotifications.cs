using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Notifications;

namespace Umbrine.Personnel.Probation;

internal sealed class ProbationNotifications(
    Probations cases,
    WorkflowNotificationReceipts receipts
) : IMyProbationNotifications, IProbationNotificationEmailDelivery
{
    public async Task<IReadOnlyList<ProbationNotification>> ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await cases.CurrentNotificationsAsync(cancellationToken);
        var read = await receipts.ReadKeysAsync(
            userId,
            items.Select(ReceiptKey),
            cancellationToken
        );
        return items
            .Select(item => item with { IsRead = read.Contains(ReceiptKey(item)) })
            .ToArray();
    }

    public async Task MarkReadAsync(
        ProbationNotificationKey key,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await cases.CurrentNotificationsAsync(cancellationToken, key.CaseId);
        if (!items.Any(item => item.Key == key))
            throw new ProbationNotFoundException();

        await receipts.MarkReadAsync("probation", userId, ReceiptKey(key), cancellationToken);
    }

    public async Task DeliverAsync(
        Func<DateTimeOffset?, bool> coversActivity,
        Func<string, ProbationNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await cases.CurrentNotificationsAsync(cancellationToken);
        await receipts.DeliverAsync(
            "probation",
            userId,
            items,
            notice => coversActivity(notice.ActivityAt),
            ReceiptKey,
            FindCurrentAsync,
            send,
            cancellationToken
        );
    }

    private async Task<ProbationNotification?> FindCurrentAsync(
        ProbationNotification notice,
        CancellationToken cancellationToken
    )
    {
        var (_, items) = await cases.CurrentNotificationsAsync(
            cancellationToken,
            notice.Key.CaseId
        );
        return items.SingleOrDefault(item => item.Key == notice.Key);
    }

    private static WorkflowNotificationKey ReceiptKey(ProbationNotification notice) =>
        ReceiptKey(notice.Key);

    private static WorkflowNotificationKey ReceiptKey(ProbationNotificationKey key) =>
        new(key.CaseId, $"probation.{key.Kind}", key.Occurrence);
}
