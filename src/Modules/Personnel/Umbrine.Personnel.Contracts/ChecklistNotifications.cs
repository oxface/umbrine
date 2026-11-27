namespace Umbrine.Personnel.Contracts;

public sealed record ChecklistNotificationKey(
    ChecklistPurpose Purpose,
    Guid ActivityId,
    long Occurrence
);

public sealed record ChecklistNotification(
    ChecklistNotificationKey Key,
    string Title,
    string PersonName,
    DateOnly DueOn,
    DateTimeOffset? ActivityAt,
    bool IsRead = false
);

/// <summary>Lists and acknowledges current onboarding and offboarding assignments for the admitted member.</summary>
public interface IMyChecklistNotifications
{
    Task<IReadOnlyList<ChecklistNotification>> ListCurrentAsync(
        CancellationToken cancellationToken
    );

    Task MarkReadAsync(ChecklistNotificationKey key, CancellationToken cancellationToken);
}

/// <summary>Delivers still-pending checklist assignments in the recipient's admitted context.</summary>
public interface IChecklistNotificationEmailDelivery
{
    Task DeliverAsync(
        Func<string, ChecklistNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    );
}
