using Microsoft.Extensions.Options;
using Umbrine.Access.Contracts;

namespace Umbrine.Hosting.Email;

internal sealed class SmtpInvitationEmailSender(
    IOptions<ManagedEmailOptions> options,
    ManagedEmailSender sender
) : IInvitationEmailSender
{
    public async Task SendAsync(
        Guid deliveryId,
        InvitationEmail email,
        CancellationToken cancellationToken
    )
    {
        var link = new Uri(new Uri(options.Value.PublicOrigin), $"/invitations/{email.Token}");
        var accepted = await sender.SendAsync(
            deliveryId.ToString("N"),
            email.Recipient,
            "Your Umbrine organization invitation",
            $"""
            {email.OrganizationName} has invited you to join their organization in Umbrine.

            Open this link to review and accept the invitation:
            {link}

            Sign in with the invited email address.
            Opening the link does not join the organization automatically.
            This invitation expires at {email.ExpiresAt:u}.

            If you were not expecting this invitation, you can ignore it.
            """,
            cancellationToken
        );
        if (!accepted)
            throw new InvitationEmailDeliveryException();
    }
}

internal sealed class InvitationEmailDeliveryException : Exception;
