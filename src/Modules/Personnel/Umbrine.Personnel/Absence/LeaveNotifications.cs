using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Notifications;

namespace Umbrine.Personnel.Absence;

internal sealed class LeaveNotifications(
    PersonnelAbsences absences,
    WorkflowNotificationReceipts receipts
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
        return await WithReadStateAsync(userId, items, cancellationToken);
    }

    private async Task<LeaveNotification[]> WithReadStateAsync(
        Guid userId,
        IReadOnlyCollection<LeaveNotification> rows,
        CancellationToken cancellationToken
    )
    {
        var read = await receipts.ReadKeysAsync(userId, rows.Select(ReceiptKey), cancellationToken);
        return rows.Select(row => row with { IsRead = read.Contains(ReceiptKey(row)) }).ToArray();
    }

    public async Task MarkReadAsync(LeaveNotificationKey key, CancellationToken cancellationToken)
    {
        var (userId, items) = await absences.CurrentNotificationsAsync(
            cancellationToken,
            key.AbsenceId
        );
        if (!items.Any(item => item.Key == key))
            throw new AbsenceNotFoundException();

        await receipts.MarkReadAsync("leave", userId, ReceiptKey(key), cancellationToken);
    }

    public async Task DeliverAsync(
        Func<DateTimeOffset?, bool> coversActivity,
        Func<string, LeaveNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await absences.CurrentNotificationsAsync(cancellationToken);
        await receipts.DeliverAsync(
            "leave",
            userId,
            items,
            notice => coversActivity(notice.ActivityAt),
            ReceiptKey,
            FindCurrentAsync,
            send,
            cancellationToken
        );
    }

    private async Task<LeaveNotification?> FindCurrentAsync(
        LeaveNotification notice,
        CancellationToken cancellationToken
    )
    {
        var (_, current) = await absences.CurrentNotificationsAsync(
            cancellationToken,
            notice.Key.AbsenceId
        );
        return current.SingleOrDefault(row => row.Key == notice.Key);
    }

    private static WorkflowNotificationKey ReceiptKey(LeaveNotification notice) =>
        ReceiptKey(notice.Key);

    private static WorkflowNotificationKey ReceiptKey(LeaveNotificationKey key) =>
        new(key.AbsenceId, key.Kind.ToString(), key.Occurrence);
}
