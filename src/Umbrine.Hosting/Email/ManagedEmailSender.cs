using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Umbrine.Hosting.Email;

/// <summary>Sends application mail through the configured Umbrine SMTP relay.</summary>
public sealed partial class ManagedEmailSender
{
    private readonly IOptions<ManagedEmailOptions> options;
    private readonly ILogger<ManagedEmailSender> logger;

    internal ManagedEmailSender(
        IOptions<ManagedEmailOptions> options,
        ILogger<ManagedEmailSender> logger
    )
    {
        this.options = options;
        this.logger = logger;
    }

    public async Task<bool> SendAsync(
        string deliveryId,
        string recipient,
        string subject,
        string text,
        CancellationToken cancellationToken
    )
    {
        var accepted = false;
        try
        {
            var settings = options.Value;
            using var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Umbrine", settings.FromAddress));
            message.To.Add(MailboxAddress.Parse(recipient));
            message.MessageId = $"{deliveryId}@umbrine.local";
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = text };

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
            DeliveryAccepted(logger, deliveryId);
            await smtp.DisconnectAsync(true, timeout.Token);
        }
        catch (Exception error)
            when (error is not OperationCanceledException
                || !cancellationToken.IsCancellationRequested
            )
        {
            if (!accepted)
                DeliveryFailed(logger, deliveryId, error.GetType().Name);
        }

        return accepted;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "SMTP accepted application email {DeliveryId}."
    )]
    private static partial void DeliveryAccepted(ILogger logger, string deliveryId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "SMTP did not accept application email {DeliveryId} ({FailureType})."
    )]
    private static partial void DeliveryFailed(
        ILogger logger,
        string deliveryId,
        string failureType
    );
}
