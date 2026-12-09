using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<GrowthNotificationKind>))]
public enum GrowthNotificationKind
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
    ObjectiveAgreementRequested = 11,
    ObjectiveClaimSubmitted = 12,
    ObjectiveAgreementReturned = 13,
    ObjectiveClaimReturned = 14,
}

public sealed record GrowthNotificationKey(
    GrowthNotificationKind Kind,
    Guid SubjectId,
    string Occurrence
);

public sealed record GrowthNotification(
    GrowthNotificationKey Key,
    string PersonName,
    DateOnly? DueOn,
    ReviewPreparationInboxSummary? Preparation,
    ReviewAssessmentNotification? Assessment,
    Guid? ReviewId = null,
    ObjectiveNotification? Objective = null,
    bool IsRead = false,
    DateTimeOffset? ActivityAt = null
);

public sealed record ObjectiveNotification(string Slug, string Title);

public sealed record ReviewAssessmentNotification(Guid ReviewId, string StageName);

/// <summary>Reads and acknowledges authorized Growth notifications for the current member.</summary>
public interface IMyGrowthNotifications
{
    Task<PagedResult<GrowthNotification>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the current items for a combined feed that paginates across sources.</summary>
    Task<IReadOnlyList<GrowthNotification>> ListCurrentAsync(CancellationToken cancellationToken);

    Task MarkReadAsync(GrowthNotificationKey key, CancellationToken cancellationToken);
}

/// <summary>Delivers current notices in the recipient's admitted organization context.</summary>
/// <remarks>
/// <c>coversActivity</c> is the host's email target. Notices whose activity it does not cover stay
/// in-app and are neither claimed nor sent.
/// </remarks>
public interface IGrowthNotificationEmailDelivery
{
    Task DeliverAsync(
        Func<DateTimeOffset?, bool> coversActivity,
        Func<GrowthNotificationEmail, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    );
}

public sealed record GrowthNotificationEmail(string MessageId, GrowthNotification Notice);
