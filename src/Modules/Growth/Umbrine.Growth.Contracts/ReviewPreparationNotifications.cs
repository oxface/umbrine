using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public sealed record ReviewPreparationNotification(
    Guid PersonId,
    string PersonName,
    ReviewPreparationInboxSummary Preparation,
    bool IsRead
);

public sealed record ReadReviewPreparationNotification(Guid PersonId, DateOnly TargetOn);

/// <summary>Reads and acknowledges current preparation reminders for the admitted member.</summary>
public interface IMyReviewPreparationNotifications
{
    Task<PagedResult<ReviewPreparationNotification>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    Task MarkReadAsync(
        ReadReviewPreparationNotification notification,
        CancellationToken cancellationToken
    );
}

/// <summary>Delivers pending reminders in the recipient's admitted organization context.</summary>
public interface IReviewPreparationEmailDelivery
{
    Task DeliverAsync(
        Func<ReviewPreparationEmail, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    );
}

public sealed record ReviewPreparationEmail(string MessageId, string PersonSlug, DateOnly TargetOn);
