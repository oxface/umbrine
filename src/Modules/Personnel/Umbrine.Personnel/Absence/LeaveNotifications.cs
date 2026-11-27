using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Notifications;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Absence;

internal sealed class LeaveNotifications(
    PersonnelAbsences absences,
    PersonnelDbContext db,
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
        Func<string, LeaveNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
    {
        var (userId, items) = await absences.CurrentNotificationsAsync(cancellationToken);
        await receipts.DeliverAsync(
            "leave",
            userId,
            items,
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
