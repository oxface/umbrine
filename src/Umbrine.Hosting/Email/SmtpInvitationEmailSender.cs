using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Umbrine.Access.Contracts;

namespace Umbrine.Hosting.Email;

internal sealed partial class SmtpInvitationEmailSender(
    IOptions<InvitationEmailOptions> options,
    ILogger<SmtpInvitationEmailSender> logger
) : IInvitationEmailSender
{
    public async Task SendAsync(
        Guid deliveryId,
        InvitationEmail email,
        CancellationToken cancellationToken
    )
    {
        var accepted = false;
        try
        {
            var settings = options.Value;
            var link = new Uri(new Uri(settings.PublicOrigin), $"/invitations/{email.Token}");
            using var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Umbrine", settings.FromAddress));
            message.To.Add(MailboxAddress.Parse(email.Recipient));
            message.MessageId = $"{deliveryId:N}@umbrine.local";
            message.Subject = "Your Umbrine organization invitation";
            message.Body = new TextPart("plain")
            {
                Text = $"""
                    {email.OrganizationName} has invited you to join their organization in Umbrine.

                    Open this link to review and accept the invitation:
                    {link}

                    Sign in with the invited email address.
                    Opening the link does not join the organization automatically.
                    This invitation expires at {email.ExpiresAt:u}.

                    If you were not expecting this invitation, you can ignore it.
                    """,
            };

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(
                settings.SmtpHost,
                settings.SmtpPort,
                settings.RequireStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None,
                timeout.Token
            );
            if (!string.IsNullOrEmpty(settings.Username))
                await smtp.AuthenticateAsync(
                    settings.Username,
                    settings.Password ?? string.Empty,
                    timeout.Token
                );

            await smtp.SendAsync(message, timeout.Token);
            accepted = true;
            await smtp.DisconnectAsync(true, timeout.Token);
            return;
        }
        catch (Exception error)
            when (error is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested
            )
        {
            // Do not log the recipient, message body, credentials or usable invitation token.
            if (!accepted)
            {
                DeliveryFailed(logger, error.GetType().Name);
                throw new InvitationEmailDeliveryException();
            }
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Invitation email was not accepted by SMTP ({FailureType})."
    )]
    private static partial void DeliveryFailed(ILogger logger, string failureType);
}

// Keep external exception details (which may contain message content) out of worker logs.
internal sealed class InvitationEmailDeliveryException : Exception;
