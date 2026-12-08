using System.Text.Json;
using Gloaming.Messaging;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Availability;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed record InvitationEmailDeliveryV1(Guid InvitationId, string ProtectedEmail);

internal sealed class InvitationEmailPublisher(
    AccessDbContext db,
    IInvitationEmailProtector protector,
    IInvitationEmailSender sender,
    TimeProvider clock
) : IMessagePublisher
{
    internal const string Route = "access.invitation-email";
    internal const string MessageName = "access.invitation-email-requested";

    public async Task PublishAsync(OutgoingMessage message, CancellationToken cancellationToken)
    {
        if (
            message.RouteKey != Route
            || message.MessageName != MessageName
            || message.SchemaVersion != 1
            || !Guid.TryParse(message.TenantKey, out var organizationId)
        )
            throw new InvalidOperationException("Unsupported Access delivery contract.");
        var payload = message.Payload.Deserialize<InvitationEmailDeliveryV1>()
            ?? throw new InvalidOperationException("Missing invitation delivery payload.");

        var now = clock.GetUtcNow();
        var eligible = await db
            .Invitations.AsNoTracking()
            .PendingAt(now)
            .NotSupersededByReadmission()
            .AnyAsync(
                invitation =>
                    invitation.OrganizationId == organizationId
                    && invitation.Id == payload.InvitationId,
                cancellationToken
            );
        if (!eligible)
            return;

        // Acceptance rejects a suspended organization; retain the message for its remaining validity.
        if (await db.SuspendedOrganizations().ContainsAsync(organizationId, cancellationToken))
            throw new InvitationDeliveryWithheldException();

        await sender.SendAsync(
            message.MessageId,
            protector.Unprotect(payload.ProtectedEmail),
            cancellationToken
        );
    }
}
