using Microsoft.Extensions.DependencyInjection;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Notifications;

namespace Umbrine.Personnel.Checklists;

internal sealed class ChecklistNotifications(
    [FromKeyedServices(ChecklistPurpose.Onboarding)] ChecklistCases onboarding,
    [FromKeyedServices(ChecklistPurpose.Offboarding)] ChecklistCases offboarding,
    WorkflowNotificationReceipts receipts
) : IMyChecklistNotifications, IChecklistNotificationEmailDelivery
{
    private const string Source = "checklists";

    public async Task<IReadOnlyList<ChecklistNotification>> ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        var userId = await onboarding.RequireActiveAssigneeAsync(cancellationToken);
        var items = await ListAssignedAsync(userId, cancellationToken);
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
        ChecklistNotificationKey key,
        CancellationToken cancellationToken
    )
    {
        var userId = await onboarding.RequireActiveAssigneeAsync(cancellationToken);
        if (await FindCurrentAsync(userId, key, cancellationToken) is null)
            throw new ChecklistNotFoundException();

        await receipts.MarkReadAsync(Source, userId, ReceiptKey(key), cancellationToken);
    }

    public async Task DeliverAsync(
        Func<DateTimeOffset?, bool> coversActivity,
        Func<string, ChecklistNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
    {
        var userId = await onboarding.RequireActiveAssigneeAsync(cancellationToken);
        var items = await ListAssignedAsync(userId, cancellationToken);
        await receipts.DeliverAsync(
            Source,
            userId,
            items,
            notice => coversActivity(notice.ActivityAt),
            ReceiptKey,
            async (notice, token) =>
            {
                await onboarding.RequireActiveAssigneeAsync(token);
                return await FindCurrentAsync(userId, notice.Key, token);
            },
            send,
            cancellationToken
        );
    }

    private async Task<ChecklistNotification[]> ListAssignedAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var arrivals = await onboarding.ListPendingAssignmentsAsync(userId, cancellationToken);
        var departures = await offboarding.ListPendingAssignmentsAsync(userId, cancellationToken);
        return
        [
            .. arrivals.Select(item => ToNotice(ChecklistPurpose.Onboarding, item)),
            .. departures.Select(item => ToNotice(ChecklistPurpose.Offboarding, item)),
        ];
    }

    private async Task<ChecklistNotification?> FindCurrentAsync(
        Guid userId,
        ChecklistNotificationKey key,
        CancellationToken cancellationToken
    )
    {
        var service = key.Purpose switch
        {
            ChecklistPurpose.Onboarding => onboarding,
            ChecklistPurpose.Offboarding => offboarding,
            _ => throw new ChecklistNotFoundException(),
        };
        var items = await service.ListPendingAssignmentsAsync(
            userId,
            cancellationToken,
            key.ActivityId
        );
        var assignment = items.SingleOrDefault(item => item.Occurrence == key.Occurrence);
        return assignment is null ? null : ToNotice(key.Purpose, assignment);
    }

    private static ChecklistNotification ToNotice(
        ChecklistPurpose purpose,
        ChecklistCases.PendingChecklistAssignment assignment
    ) =>
        new(
            new(purpose, assignment.Item.ActivityId, assignment.Occurrence),
            assignment.Item.Title,
            assignment.Item.PersonName,
            assignment.Item.DueOn,
            assignment.OpenedAt
        );

    private static WorkflowNotificationKey ReceiptKey(ChecklistNotification notice) =>
        ReceiptKey(notice.Key);

    private static WorkflowNotificationKey ReceiptKey(ChecklistNotificationKey key) =>
        new(key.ActivityId, $"checklist.{key.Purpose}", key.Occurrence);
}
