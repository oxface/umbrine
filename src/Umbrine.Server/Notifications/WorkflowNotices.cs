using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Umbrine.Access.Contracts;
using Umbrine.Hosting.Email;

namespace Umbrine.Server.Notifications;

// This key crosses browser JSON in both directions; keep the full signed integer as decimal text.
internal sealed record EmployeeWorkflowNoticeKey(
    string Kind,
    Guid SubjectId,
    string Occurrence = "0"
)
{
    internal static EmployeeWorkflowNoticeKey From(WorkflowNoticeKey key) =>
        new(key.Kind, key.SubjectId, key.Occurrence.ToString(CultureInfo.InvariantCulture));

    internal WorkflowNoticeKey? ToKey() =>
        long.TryParse(
            Occurrence,
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out var value
        )
            ? new(Kind, SubjectId, value)
            : null;
}

internal sealed record WorkflowNoticeResponse(
    EmployeeWorkflowNoticeKey Key,
    DateTimeOffset ActivityAt,
    WorkflowNoticePortal Portal,
    string Path,
    string? Title,
    DateTimeOffset? DueAt = null
);

internal sealed record EmployeeWorkflowNotice(WorkflowNoticeResponse Notice, bool IsRead)
{
    internal static EmployeeWorkflowNotice From(WorkflowNotice notice, bool isRead) =>
        new(
            new(
                EmployeeWorkflowNoticeKey.From(notice.Key),
                notice.ActivityAt,
                notice.Portal,
                notice.Path,
                notice.Title,
                notice.DueAt
            ),
            isRead
        );
}

internal sealed partial class WorkflowNotices(
    IEnumerable<IWorkflowNoticeSource> sources,
    IWorkflowNoticeReceipts receipts,
    ILogger<WorkflowNotices> logger
)
{
    internal async Task<IReadOnlyList<(WorkflowNotice Notice, bool IsRead)>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        var notices = await ListCurrentAsync(cancellationToken);
        var stored = await LoadReceiptsAsync(notices, cancellationToken);
        return notices
            .Select(item => (item, stored.TryGetValue(item.Key, out var receipt) && receipt.IsRead))
            .ToArray();
    }

    internal async Task<bool> MarkReadAsync(
        WorkflowNoticeKey key,
        CancellationToken cancellationToken
    )
    {
        foreach (var source in sources)
        {
            if (!(await source.ListCurrentAsync(cancellationToken)).Any(item => item.Key == key))
                continue;

            await receipts.MarkReadAsync(key, cancellationToken);
            return true;
        }

        return false;
    }

    internal async Task DeliverAsync(
        ManagedEmailSender sender,
        ReviewReminderEmailOptions options,
        NotificationOrganization organization,
        Guid recipientId,
        INotificationAudience audience,
        CancellationToken cancellationToken
    )
    {
        foreach (var source in sources)
        {
            try
            {
                await DeliverSourceAsync(
                    source,
                    sender,
                    options,
                    organization,
                    recipientId,
                    audience,
                    cancellationToken
                );
            }
            catch (AccessDeniedException)
            {
                // Admission was lost during the scan.
                return;
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                SourceFailed(logger, source.GetType().Name, organization.Id, error.GetType().Name);
            }
        }
    }

    private async Task DeliverSourceAsync(
        IWorkflowNoticeSource source,
        ManagedEmailSender sender,
        ReviewReminderEmailOptions options,
        NotificationOrganization organization,
        Guid recipientId,
        INotificationAudience audience,
        CancellationToken cancellationToken
    )
    {
        var notices = await source.ListCurrentAsync(cancellationToken);
        var stored = await LoadReceiptsAsync(notices, cancellationToken);
        NotificationEmailTarget? target = null;
        foreach (var item in notices)
        {
            if (stored.TryGetValue(item.Key, out var receipt) && receipt.WasEmailed)
                continue;

            target ??= await audience.FindEmailTargetAsync(
                organization.Id,
                recipientId,
                cancellationToken
            );
            if (target is null)
                return;

            // Activity before admission or email enablement stays in-app only.
            if (!target.Covers(item.ActivityAt))
                continue;

            var lease = await receipts.ClaimEmailAsync(item.Key, cancellationToken);
            if (lease is null)
                continue;

            var current = (await source.ListCurrentAsync(cancellationToken)).SingleOrDefault(
                notice => notice.Key == item.Key
            );
            if (current is null)
                continue;

            target = await audience.FindEmailTargetAsync(
                organization.Id,
                recipientId,
                cancellationToken
            );
            if (target is null)
                return;

            if (!target.Covers(current.ActivityAt))
                continue;

            var sent = await SendAsync(
                sender,
                options,
                organization,
                recipientId,
                target.Address,
                current,
                cancellationToken
            );
            if (sent)
                await receipts.CompleteEmailAsync(item.Key, lease.Value, cancellationToken);
        }
    }

    private async Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        var notices = new List<WorkflowNotice>();
        foreach (var source in sources)
            notices.AddRange(await source.ListCurrentAsync(cancellationToken));

        return notices;
    }

    private async Task<Dictionary<WorkflowNoticeKey, WorkflowNoticeReceipt>> LoadReceiptsAsync(
        IReadOnlyList<WorkflowNotice> notices,
        CancellationToken cancellationToken
    )
    {
        var stored = await receipts.ListCurrentAsync(
            notices.Select(item => item.Key.SubjectId).Distinct().ToArray(),
            cancellationToken
        );
        return stored.ToDictionary(item => item.Key);
    }

    private static Task<bool> SendAsync(
        ManagedEmailSender sender,
        ReviewReminderEmailOptions options,
        NotificationOrganization organization,
        Guid recipientId,
        string address,
        WorkflowNotice notice,
        CancellationToken cancellationToken
    )
    {
        var origin = notice.Portal switch
        {
            WorkflowNoticePortal.Employee => options.EmployeeOrigin,
            WorkflowNoticePortal.Projects => options.ProjectsOrigin,
            WorkflowNoticePortal.Hiring => options.HiringOrigin,
            WorkflowNoticePortal.Organization => options.OrganizationOrigin,
            _ => throw new ArgumentOutOfRangeException(nameof(notice)),
        };
        var subject = notice.Key.Kind switch
        {
            "hiring.opening-review" => "Opening preparation ready for review",
            "hiring.opening-prepare" => "Opening preparation assigned",
            "hiring.opening-reviewed" => "Opening preparation reviewed",
            "hiring.interview-assigned" => "Interview activity assigned",
            "hiring.feedback-requested" => "Interview feedback requested",
            "hiring.decision-requested" => "Hiring decision requested",
            "hiring.decision-ready" => "Hiring stage ready for a decision",
            "hiring.correction-review" => "Hiring decision needs re-review",
            "handbook.published" => "Handbook page published",
            "expert.invited" => "Expert invitation received",
            "expert.accepted" => "Expert invitation accepted",
            "expert.declined" => "Expert invitation declined",
            "assignment.requested" => "Project assignment requested",
            "assignment.approved" => "Project assignment request approved",
            "assignment.declined" => "Project assignment request declined",
            "time.review" => "Time entries ready for review",
            "time.review-designation" => "Project reviewer must be designated",
            "time.approved" => "Time entries approved",
            "time.returned" => "Time entries returned",
            "time.correction-review" => "Time correction ready for review",
            "time.correction-approved" => "Time correction approved",
            "time.correction-returned" => "Time correction returned",
            "time.advance-overtime-review" => "Advance overtime requested",
            "time.overtime-review" => "Reported overtime requested",
            "time.overtime-approved" => "Overtime approved",
            "time.overtime-refused" => "Overtime request declined",
            "time.overtime-approver-reassignment" => "Overtime approver needs reassignment",
            "time.absence-adjustment-review" => "Absence adjustment ready for review",
            "time.absence-adjustment-applied" => "Absence adjustment applied",
            "time.weekly-deadline" => "Weekly time reporting deadline",
            "time.monthly-deadline" => "Monthly time reporting deadline",
            "time.month-closed" => "Reporting month closed",
            _ => throw new ArgumentOutOfRangeException(nameof(notice)),
        };
        var link = new Uri(
            new Uri(origin),
            $"/organizations/{Uri.EscapeDataString(organization.Slug)}{notice.Path}"
        );
        var key = FormattableString.Invariant(
            $"workflow.{organization.Id:N}.{recipientId:N}.{notice.Key.Kind}.{notice.Key.SubjectId:N}.{notice.Key.Occurrence}"
        );
        var messageId = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        return sender.SendAsync(
            messageId,
            address,
            subject,
            $"""
            {subject} in {organization.Name}.

            Open the details in Umbrine:
            {link}
            """,
            cancellationToken
        );
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Notification source {Source} for organization {OrganizationId} was deferred ({FailureType})."
    )]
    private static partial void SourceFailed(
        ILogger logger,
        string source,
        Guid organizationId,
        string failureType
    );
}
