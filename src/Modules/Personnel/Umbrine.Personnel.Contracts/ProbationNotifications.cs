using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ProbationNotificationKind>))]
public enum ProbationNotificationKind
{
    EndApproaching = 1,
    DecisionReady = 2,
    Extended = 3,
    Cancelled = 4,
    DecisionRecorded = 5,
}

public sealed record ProbationNotificationKey(
    ProbationNotificationKind Kind,
    Guid CaseId,
    long Occurrence
);

public sealed record ProbationNotification(
    ProbationNotificationKey Key,
    string PersonName,
    DateOnly? EndOn,
    DateTimeOffset? ActivityAt,
    bool IsRead = false
);

/// <summary>Reads and acknowledges probation notices for the current admitted member.</summary>
public interface IMyProbationNotifications
{
    Task<IReadOnlyList<ProbationNotification>> ListCurrentAsync(
        CancellationToken cancellationToken
    );

    Task MarkReadAsync(ProbationNotificationKey key, CancellationToken cancellationToken);
}

/// <summary>Delivers probation notices that are still relevant to the current recipient.</summary>
/// <remarks>
/// <c>coversActivity</c> is the host's email target. Notices whose activity it does not cover stay
/// in-app and are neither claimed nor sent.
/// </remarks>
public interface IProbationNotificationEmailDelivery
{
    Task DeliverAsync(
        Func<DateTimeOffset?, bool> coversActivity,
        Func<string, ProbationNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    );
}
