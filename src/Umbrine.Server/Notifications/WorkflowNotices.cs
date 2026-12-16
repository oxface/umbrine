using System.Collections.Frozen;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Pages;
using Umbrine.Hiring;
using Umbrine.Projects.AssignmentRequests;
using Umbrine.Projects.ExpertRequests;
using Umbrine.TimeReporting;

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

/// <summary>Sends one workflow email and reports whether the relay accepted it.</summary>
internal delegate Task<bool> WorkflowEmailSend(
    string deliveryId,
    string recipient,
    string subject,
    string text,
    CancellationToken cancellationToken
);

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
        WorkflowEmailSend send,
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
                    send,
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
        WorkflowEmailSend send,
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

            // Resolve the subject before claiming a lease; a kind without one must not hold a
            // receipt or stop the notices that follow it.
            if (SubjectFor(item.Key.Kind) is not { } subject)
            {
                UnmappedKind(logger, item.Key.Kind, source.GetType().Name);
                continue;
            }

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

            // Recheck only the claimed key; a source can answer it without a full listing, and a
            // different occurrence of the same subject is not this notice.
            var current = await source.FindCurrentAsync(item.Key, cancellationToken);
            if (current is null || current.Key != item.Key)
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
                send,
                options,
                organization,
                recipientId,
                target.Address,
                current,
                subject,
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

    /// <summary>
    /// Gets the email subject for each notice kind, keyed by the kind constants each module's
    /// catalogue declares. Architecture tests require one entry per catalogued kind.
    /// </summary>
    internal static readonly FrozenDictionary<string, string> Subjects = new Dictionary<
        string,
        string
    >
    {
        [HiringNoticeKinds.OpeningReview] = "Opening preparation ready for review",
        [HiringNoticeKinds.OpeningPrepare] = "Opening preparation assigned",
        [HiringNoticeKinds.OpeningReviewed] = "Opening preparation reviewed",
        [HiringNoticeKinds.InterviewAssigned] = "Interview activity assigned",
        [HiringNoticeKinds.FeedbackRequested] = "Interview feedback requested",
        [HiringNoticeKinds.DecisionRequested] = "Hiring decision requested",
        [HiringNoticeKinds.DecisionReady] = "Hiring stage ready for a decision",
        [HiringNoticeKinds.CorrectionReview] = "Hiring decision needs re-review",
        [HandbookNoticeKinds.Published] = "Handbook page published",
        [ExpertNoticeKinds.Invited] = "Expert invitation received",
        [ExpertNoticeKinds.Accepted] = "Expert invitation accepted",
        [ExpertNoticeKinds.Declined] = "Expert invitation declined",
        [AssignmentRequestNoticeKinds.Requested] = "Project assignment requested",
        [AssignmentRequestNoticeKinds.Approved] = "Project assignment request approved",
        [AssignmentRequestNoticeKinds.Declined] = "Project assignment request declined",
        [TimeReportingNoticeKinds.Review] = "Time entries ready for review",
        [TimeReportingNoticeKinds.ReviewDesignation] = "Project reviewer must be designated",
        [TimeReportingNoticeKinds.Approved] = "Time entries approved",
        [TimeReportingNoticeKinds.Returned] = "Time entries returned",
        [TimeReportingNoticeKinds.CorrectionReview] = "Time correction ready for review",
        [TimeReportingNoticeKinds.CorrectionApproved] = "Time correction approved",
        [TimeReportingNoticeKinds.CorrectionReturned] = "Time correction returned",
        [TimeReportingNoticeKinds.AdvanceOvertimeReview] = "Advance overtime requested",
        [TimeReportingNoticeKinds.OvertimeReview] = "Reported overtime requested",
        [TimeReportingNoticeKinds.OvertimeApproved] = "Overtime approved",
        [TimeReportingNoticeKinds.OvertimeRefused] = "Overtime request declined",
        [TimeReportingNoticeKinds.OvertimeApproverReassignment] =
            "Overtime approver needs reassignment",
        [TimeReportingNoticeKinds.AbsenceAdjustmentReview] = "Absence adjustment ready for review",
        [TimeReportingNoticeKinds.AbsenceAdjustmentApplied] = "Absence adjustment applied",
        [TimeReportingNoticeKinds.WeeklyDeadline] = "Weekly time reporting deadline",
        [TimeReportingNoticeKinds.MonthlyDeadline] = "Monthly time reporting deadline",
        [TimeReportingNoticeKinds.MonthClosed] = "Reporting month closed",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Returns the email subject for a notice kind, or null when it has none.</summary>
    internal static string? SubjectFor(string kind) => Subjects.GetValueOrDefault(kind);

    private static Task<bool> SendAsync(
        WorkflowEmailSend send,
        ReviewReminderEmailOptions options,
        NotificationOrganization organization,
        Guid recipientId,
        string address,
        WorkflowNotice notice,
        string subject,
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
        var link = new Uri(
            new Uri(origin),
            $"/organizations/{Uri.EscapeDataString(organization.Slug)}{notice.Path}"
        );
        var key = FormattableString.Invariant(
            $"workflow.{organization.Id:N}.{recipientId:N}.{notice.Key.Kind}.{notice.Key.SubjectId:N}.{notice.Key.Occurrence}"
        );
        var messageId = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        return send(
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
        Message = "Workflow notice kind {NoticeKind} from source {Source} has no email subject and was skipped."
    )]
    private static partial void UnmappedKind(ILogger logger, string noticeKind, string source);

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
