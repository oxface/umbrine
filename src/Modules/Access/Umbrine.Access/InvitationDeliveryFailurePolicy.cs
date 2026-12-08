using Gloaming.Messaging.EntityFrameworkCore;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

/// <summary>
/// Signals that a still-valid invitation must wait for its organization to be reactivated.
/// The message is deliberately fixed so logs never carry the recipient, token or organization name.
/// </summary>
internal sealed class InvitationDeliveryWithheldException()
    : Exception("Invitation delivery is withheld while the organization is suspended.");

internal sealed record InvitationDeliveryRetry(TimeSpan FailureDelay, TimeSpan WithheldDelay)
{
    internal static readonly TimeSpan MaximumWithheldDelay = TimeSpan.FromHours(1);
}

/// <summary>
/// Keeps suspended-organization invitations queued with a capped backoff instead of dead-lettering
/// them; the publisher completes the message once the invitation is no longer valid. Other
/// publisher failures retain the dispatcher's ordinary retry delay.
/// </summary>
internal sealed class InvitationDeliveryFailurePolicy(InvitationDeliveryRetry retry)
    : IOutboxFailurePolicy<AccessDbContext>
{
    internal const string WithheldCode = "organization-suspended";
    internal const string FailedCode = "delivery-failed";

    public OutboxFailureDecision Decide(OutboxFailure failure) =>
        failure.Exception is InvitationDeliveryWithheldException
            ? new OutboxFailureDecision.RetryAfter(
                WithheldDelay(failure.FailuresSinceRedrive),
                WithheldCode
            )
            : new OutboxFailureDecision.RetryAfter(retry.FailureDelay, FailedCode);

    // Doubles from the base delay for each failure since the latest redrive, up to one hour.
    private TimeSpan WithheldDelay(long failuresSinceRedrive)
    {
        var doublings = (int)Math.Clamp(failuresSinceRedrive - 1, 0, 16);
        var delay = retry.WithheldDelay * Math.Pow(2, doublings);
        return delay < InvitationDeliveryRetry.MaximumWithheldDelay
            ? delay
            : InvitationDeliveryRetry.MaximumWithheldDelay;
    }
}
