using Gloaming.ActorIdentity;
using Gloaming.Tenancy;
using Microsoft.Extensions.Options;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Hosting.Email;

namespace Umbrine.Server.Notifications;

internal sealed partial class ReviewReminderEmail(
    IServiceScopeFactory scopeFactory,
    IOptions<ReviewReminderEmailOptions> options,
    ILogger<ReviewReminderEmail> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.ScanInterval);
        do
        {
            try
            {
                await ScanAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                ScanFailed(logger, error.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        using var scan = scopeFactory.CreateScope();
        var audience = scan.ServiceProvider.GetRequiredService<INotificationAudience>();
        var afterId = Guid.Empty;
        const int batchSize = 50;
        while (true)
        {
            var organizations = await audience.ListOrganizationsAsync(
                afterId,
                batchSize,
                cancellationToken
            );
            foreach (var organization in organizations)
            {
                var recipients = await audience.ListRecipientsAsync(
                    organization.Id,
                    PerformanceReviewPermissions.Prepare,
                    cancellationToken
                );
                foreach (var recipient in recipients)
                    await DeliverAsync(organization, recipient.UserId, cancellationToken);
            }

            if (organizations.Count < batchSize)
                return;

            afterId = organizations[^1].Id;
        }
    }

    private async Task DeliverAsync(
        NotificationOrganization organization,
        Guid recipientId,
        CancellationToken cancellationToken
    )
    {
        using var scope = scopeFactory.CreateScope();
        var services = scope.ServiceProvider;
        // Reuse recipient-level admission and the same live reminder projection as the Inbox.
        // This scope can record delivery receipts only. It does not act on reviews.
        services
            .GetRequiredService<ActorContextAccessor>()
            .Initialize(new ActorContext(Actor.Human(new ActorId(recipientId.ToString("D")))));
        services
            .GetRequiredService<TenantContextAccessor>()
            .Initialize(TenantContext.ForTenant(new TenantId(organization.Id.ToString("D"))));

        try
        {
            var delivery = services.GetRequiredService<IReviewPreparationEmailDelivery>();
            var audience = services.GetRequiredService<INotificationAudience>();
            var sender = services.GetRequiredService<ManagedEmailSender>();
            await delivery.DeliverAsync(
                async (message, token) =>
                {
                    var address = await audience.FindVerifiedEmailAsync(recipientId, token);
                    if (address is null)
                        return false;

                    var relativeUrl =
                        $"/organizations/{Uri.EscapeDataString(organization.Slug)}/performance-reviews"
                        + $"?section=schedule&person={Uri.EscapeDataString(message.PersonSlug)}";
                    var link = new Uri(new Uri(options.Value.GrowthOrigin), relativeUrl);
                    return await sender.SendAsync(
                        message.MessageId,
                        address,
                        "Performance review preparation due",
                        FormattableString.Invariant(
                            $"""
                            A performance review is ready for you to prepare in {organization.Name}.

                            Review target: {message.TargetOn:yyyy-MM-dd}

                            Open the review schedule in Umbrine:
                            {link}
                            """
                        ),
                        token
                    );
                },
                cancellationToken
            );
        }
        catch (AccessDeniedException)
        {
            // Admission can change after the audience was selected.
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Review preparation reminder scan failed ({FailureType}). Retrying at the next scan."
    )]
    private static partial void ScanFailed(ILogger logger, string failureType);
}
