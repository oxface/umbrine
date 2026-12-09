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
/// <remarks>
/// <c>coversActivity</c> is the host's email target. Notices whose activity it does not cover stay
/// in-app and are neither claimed nor sent.
/// </remarks>
public interface IChecklistNotificationEmailDelivery
{
    Task DeliverAsync(
        Func<DateTimeOffset?, bool> coversActivity,
        Func<string, ChecklistNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    );
}
