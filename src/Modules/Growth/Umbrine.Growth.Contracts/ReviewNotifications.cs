using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ReviewNotificationKind>))]
public enum ReviewNotificationKind
{
    PreparationDue = 1,
    AssessmentAssigned = 2,
    AssessmentReturned = 3,
    ConsolidationAssigned = 4,
    ApprovalRequested = 5,
    ReviewRequestReceived = 6,
    ReviewRequestInPreparation = 7,
    ReviewRequestDeclined = 8,
    ReviewRequestCancelled = 9,
    ResultReleased = 10,
}

public sealed record ReviewNotificationKey(
    ReviewNotificationKind Kind,
    Guid SubjectId,
    string Occurrence
);

public sealed record ReviewNotification(
    ReviewNotificationKey Key,
    string PersonName,
    DateOnly? DueOn,
    ReviewPreparationInboxSummary? Preparation,
    ReviewAssessmentNotification? Assessment,
    Guid? ReviewId = null,
    bool IsRead = false
);

public sealed record ReviewAssessmentNotification(Guid ReviewId, string StageName);

/// <summary>Reads and acknowledges authorized performance review notifications for the current member.</summary>
public interface IMyReviewNotifications
{
    Task<PagedResult<ReviewNotification>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    Task MarkReadAsync(ReviewNotificationKey key, CancellationToken cancellationToken);
}

/// <summary>Delivers current notices in the recipient's admitted organization context.</summary>
public interface IReviewNotificationEmailDelivery
{
    Task DeliverAsync(
        Func<ReviewNotificationEmail, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    );
}

public sealed record ReviewNotificationEmail(string MessageId, ReviewNotification Notice);
