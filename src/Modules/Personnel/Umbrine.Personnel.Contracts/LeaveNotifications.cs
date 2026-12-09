using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Personnel.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<LeaveNotificationKind>))]
public enum LeaveNotificationKind
{
    ApprovalRequested = 1,
    CoverageRequested = 2,
    LeaveConfirmed = 3,
    LeaveRejected = 4,
    CoverageDeclined = 5,
    LeaveCancelled = 6,
}

public sealed record LeaveNotificationKey(
    LeaveNotificationKind Kind,
    Guid AbsenceId,
    long Occurrence
);

public sealed record LeaveNotification(
    LeaveNotificationKey Key,
    string PersonName,
    DateOnly StartOn,
    DateOnly EndOn,
    bool IsRead = false,
    DateTimeOffset? ActivityAt = null
);

/// <summary>Lists and acknowledges current planned leave notices for the admitted member.</summary>
public interface IMyLeaveNotifications
{
    Task<PagedResult<LeaveNotification>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the current items for a combined feed that paginates across sources.</summary>
    Task<IReadOnlyList<LeaveNotification>> ListCurrentAsync(CancellationToken cancellationToken);

    Task MarkReadAsync(LeaveNotificationKey key, CancellationToken cancellationToken);
}

/// <summary>Delivers relevant leave notices in the recipient's admitted organization context.</summary>
/// <remarks>
/// <c>coversActivity</c> is the host's email target. Notices whose activity it does not cover stay
/// in-app and are neither claimed nor sent.
/// </remarks>
public interface ILeaveNotificationEmailDelivery
{
    Task DeliverAsync(
        Func<DateTimeOffset?, bool> coversActivity,
        Func<string, LeaveNotification, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    );
}
