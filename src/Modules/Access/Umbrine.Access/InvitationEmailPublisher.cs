using System.Text.Json;
using Gloaming.Messaging;
using Microsoft.EntityFrameworkCore;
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
        var payload =
            message.Payload.Deserialize<InvitationEmailDeliveryV1>()
            ?? throw new InvalidOperationException("Missing invitation delivery payload.");
        // Privileged dispatcher: explicitly constrain the business lookup; payload metadata grants no access.
        var now = clock.GetUtcNow();
        var pending = await db
            .Invitations.AsNoTracking()
            .AnyAsync(
                x =>
                    x.Id == payload.InvitationId
                    && x.OrganizationId == organizationId
                    && x.AcceptedBy == null
                    && !x.IsRevoked
                    && x.ExpiresAt > now,
                cancellationToken
            );
        if (!pending)
            return;

        await sender.SendAsync(
            message.MessageId,
            protector.Unprotect(payload.ProtectedEmail),
            cancellationToken
        );
    }
}
