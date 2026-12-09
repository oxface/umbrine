using Gloaming.ActorIdentity;
using Gloaming.Tenancy;
using Microsoft.Extensions.Options;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Hosting.Email;
using Umbrine.Personnel.Contracts;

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
                var afterUserId = Guid.Empty;
                while (true)
                {
                    var recipients = await audience.ListRecipientsAsync(
                        organization.Id,
                        afterUserId,
                        batchSize,
                        cancellationToken
                    );
                    foreach (var recipient in recipients)
                        await DeliverAsync(organization, recipient.UserId, cancellationToken);

                    if (recipients.Count < batchSize)
                        break;

                    afterUserId = recipients[^1].UserId;
                }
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
        // Use the recipient's admission and the source module's live projection.
        services
            .GetRequiredService<ActorContextAccessor>()
            .Initialize(new ActorContext(Actor.Human(new ActorId(recipientId.ToString("D")))));
        services
            .GetRequiredService<TenantContextAccessor>()
            .Initialize(TenantContext.ForTenant(new TenantId(organization.Id.ToString("D"))));

        var audience = services.GetRequiredService<INotificationAudience>();
        var sender = services.GetRequiredService<ManagedEmailSender>();
        var workflow = services.GetRequiredService<WorkflowNotices>();
        await DeliverSourceAsync(
            () =>
                workflow.DeliverAsync(
                    sender.SendAsync,
                    options.Value,
                    organization,
                    recipientId,
                    audience,
                    cancellationToken
                ),
            cancellationToken
        );
        // The target is a prefilter: modules claim receipts only for activity it covers, and the
        // rest stays in-app. Each send reads the target again just before SMTP.
        var target = await FindTargetAsync(audience, organization, recipientId, cancellationToken);
        if (target is null)
            return;

        var growth = services.GetRequiredService<IGrowthNotificationEmailDelivery>();
        var leave = services.GetRequiredService<ILeaveNotificationEmailDelivery>();
        var probation = services.GetRequiredService<IProbationNotificationEmailDelivery>();
        var checklists = services.GetRequiredService<IChecklistNotificationEmailDelivery>();
        await DeliverSourceAsync(
            () =>
                growth.DeliverAsync(
                    target.Covers,
                    (message, token) =>
                        SendToCurrentTargetAsync(
                            audience,
                            organization,
                            recipientId,
                            message.Notice.ActivityAt,
                            (address, sendToken) =>
                                SendAsync(
                                    sender,
                                    options.Value,
                                    organization,
                                    address,
                                    message,
                                    sendToken
                                ),
                            token
                        ),
                    cancellationToken
                ),
            cancellationToken
        );
        await DeliverSourceAsync(
            () =>
                leave.DeliverAsync(
                    target.Covers,
                    (messageId, notice, token) =>
                        SendToCurrentTargetAsync(
                            audience,
                            organization,
                            recipientId,
                            notice.ActivityAt,
                            (address, sendToken) =>
                                LeaveNotificationEmail.SendAsync(
                                    sender,
                                    options.Value.EmployeeOrigin,
                                    organization,
                                    address,
                                    messageId,
                                    notice,
                                    sendToken
                                ),
                            token
                        ),
                    cancellationToken
                ),
            cancellationToken
        );
        await DeliverSourceAsync(
            () =>
                probation.DeliverAsync(
                    target.Covers,
                    (messageId, notice, token) =>
                        SendToCurrentTargetAsync(
                            audience,
                            organization,
                            recipientId,
                            notice.ActivityAt,
                            (address, sendToken) =>
                                ProbationNotificationEmail.SendAsync(
                                    sender,
                                    options.Value.PersonnelOrigin,
                                    organization,
                                    address,
                                    messageId,
                                    notice,
                                    sendToken
                                ),
                            token
                        ),
                    cancellationToken
                ),
            cancellationToken
        );
        await DeliverSourceAsync(
            () =>
                checklists.DeliverAsync(
                    target.Covers,
                    (messageId, notice, token) =>
                        SendToCurrentTargetAsync(
                            audience,
                            organization,
                            recipientId,
                            notice.ActivityAt,
                            (address, sendToken) =>
                                ChecklistNotificationEmail.SendAsync(
                                    sender,
                                    options.Value.EmployeeOrigin,
                                    organization,
                                    address,
                                    messageId,
                                    notice,
                                    sendToken
                                ),
                            token
                        ),
                    cancellationToken
                ),
            cancellationToken
        );
    }

    private async Task<NotificationEmailTarget?> FindTargetAsync(
        INotificationAudience audience,
        NotificationOrganization organization,
        Guid recipientId,
        CancellationToken cancellationToken
    )
    {
        NotificationEmailTarget? target = null;
        await DeliverSourceAsync(
            async () =>
                target = await audience.FindEmailTargetAsync(
                    organization.Id,
                    recipientId,
                    cancellationToken
                ),
            cancellationToken
        );
        return target;
    }

    /// <summary>
    /// Sends only to the recipient's current target: a target that vanished or no longer covers
    /// the notice declines the send, and a changed address receives it.
    /// </summary>
    private static async Task<bool> SendToCurrentTargetAsync(
        INotificationAudience audience,
        NotificationOrganization organization,
        Guid recipientId,
        DateTimeOffset? activityAt,
        Func<string, CancellationToken, Task<bool>> send,
        CancellationToken cancellationToken
    )
    {
        var current = await audience.FindEmailTargetAsync(
            organization.Id,
            recipientId,
            cancellationToken
        );
        return current is not null
            && current.Covers(activityAt)
            && await send(current.Address, cancellationToken);
    }

    private async Task DeliverSourceAsync(Func<Task> deliver, CancellationToken cancellationToken)
    {
        try
        {
            await deliver();
        }
        catch (AccessDeniedException)
        {
            // Admission can change after the audience was selected.
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            ScanFailed(logger, error.GetType().Name);
        }
    }

    private static Task<bool> SendAsync(
        ManagedEmailSender sender,
        ReviewReminderEmailOptions settings,
        NotificationOrganization organization,
        string address,
        GrowthNotificationEmail message,
        CancellationToken cancellationToken
    )
    {
        var root = $"/organizations/{Uri.EscapeDataString(organization.Slug)}/performance-reviews";
        var notice = message.Notice;
        var resultPath = $"{root}/{notice.ReviewId:D}?section=result";
        var (subject, description, action, path) = notice.Objective is { } objective
            ? ObjectiveNotificationEmail.For(notice.Key.Kind, objective.Slug, organization.Slug)
            : ReviewMessage(notice, root, resultPath);
        var origin = notice.Key.Kind
            is GrowthNotificationKind.ReviewRequestInPreparation
                or GrowthNotificationKind.ReviewRequestDeclined
                or GrowthNotificationKind.ReviewRequestCancelled
            ? settings.EmployeeOrigin
            : settings.GrowthOrigin;
        var link = new Uri(new Uri(origin), path);
        var dateLabel =
            notice.Key.Kind == GrowthNotificationKind.PreparationDue ? "Review target" : "Due date";
        var dateLine = notice.DueOn is { } due
            ? FormattableString.Invariant($"\n\n{dateLabel}: {due:yyyy-MM-dd}")
            : "";
        return sender.SendAsync(
            message.MessageId,
            address,
            subject,
            $"""
            {description} in {organization.Name}.{dateLine}

            {action}:
            {link}
            """,
            cancellationToken
        );
    }

    private static (string Subject, string Description, string Action, string Path) ReviewMessage(
        GrowthNotification notice,
        string root,
        string resultPath
    ) =>
        notice.Key.Kind switch
        {
            GrowthNotificationKind.PreparationDue => (
                "Performance review preparation due",
                "A performance review is ready for you to prepare",
                "Open the review schedule in Umbrine",
                $"{root}?section=schedule&person={Uri.EscapeDataString(notice.Preparation!.PersonSlug)}"
            ),
            GrowthNotificationKind.AssessmentAssigned => (
                "Performance review assessment assigned",
                "A performance review assessment is ready for your contribution",
                "Open your assessment in Umbrine",
                $"{root}/{notice.Assessment!.ReviewId:D}?participantId={notice.Key.SubjectId:D}"
            ),
            GrowthNotificationKind.AssessmentReturned => (
                "Performance review assessment returned",
                "Your performance review assessment has been returned for revision",
                "Open your assessment in Umbrine",
                $"{root}/{notice.Assessment!.ReviewId:D}?participantId={notice.Key.SubjectId:D}"
            ),
            GrowthNotificationKind.ConsolidationAssigned => (
                "Performance review needs consolidation",
                "A performance review is ready for you to consolidate",
                "Open the review result in Umbrine",
                resultPath
            ),
            GrowthNotificationKind.ApprovalRequested => (
                "Performance review needs approval",
                "A performance review result is ready for your decision",
                "Open the review result in Umbrine",
                resultPath
            ),
            GrowthNotificationKind.ReviewRequestReceived => (
                "Performance review requested",
                "An employee assigned to you has requested a performance review",
                "Open assigned requests in Umbrine",
                $"{root}?section=requests"
            ),
            GrowthNotificationKind.ReviewRequestInPreparation => (
                "Performance review request is in preparation",
                "HR is preparing your requested performance review",
                "Open your review requests in Umbrine",
                root
            ),
            GrowthNotificationKind.ReviewRequestDeclined => (
                "Performance review request declined",
                "HR has declined your performance review request",
                "Open your review requests in Umbrine",
                root
            ),
            GrowthNotificationKind.ReviewRequestCancelled => (
                "Requested performance review cancelled",
                "The performance review linked to your request has been cancelled",
                "Open your review requests in Umbrine",
                root
            ),
            GrowthNotificationKind.ResultReleased => (
                "Performance review result released",
                "Your approved performance review result is available",
                "Open your review result in Umbrine",
                resultPath
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(notice)),
        };

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Workflow notification scan failed ({FailureType}). Retrying at the next scan."
    )]
    private static partial void ScanFailed(ILogger logger, string failureType);
}
