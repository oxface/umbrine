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
        // Scope the lookup to the stored invitation; the database check uses its recipient and creation time.
        var now = clock.GetUtcNow();
        var eligible = await db
            .Invitations.FromSql(
                $"""
                SELECT * FROM access.invitations AS invitation
                WHERE invitation."OrganizationId" = {organizationId}
                  AND invitation."Id" = {payload.InvitationId}
                  AND NOT access.invitation_superseded_by_readmission(invitation."OrganizationId", invitation."Id")
                """
            )
            .AsNoTracking()
            .PendingAt(now)
            .AnyAsync(cancellationToken);
        if (!eligible)
            return;

        await sender.SendAsync(
            message.MessageId,
            protector.Unprotect(payload.ProtectedEmail),
            cancellationToken
        );
    }
}
