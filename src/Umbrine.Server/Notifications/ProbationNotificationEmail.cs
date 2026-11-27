using Umbrine.Access.Contracts;
using Umbrine.Hosting.Email;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Notifications;

internal static class ProbationNotificationEmail
{
    internal static Task<bool> SendAsync(
        ManagedEmailSender sender,
        string personnelOrigin,
        NotificationOrganization organization,
        string address,
        string messageId,
        ProbationNotification notice,
        CancellationToken cancellationToken
    )
    {
        var (subject, description) = notice.Key.Kind switch
        {
            ProbationNotificationKind.EndApproaching => (
                "Probation follow-up due",
                "A probation case needs your follow-up"
            ),
            ProbationNotificationKind.DecisionReady => (
                "Probation decision ready",
                "The supporting review is approved and a probation case needs your decision"
            ),
            ProbationNotificationKind.Extended => (
                "Probation extended",
                "Your probation end date has changed"
            ),
            ProbationNotificationKind.Cancelled => (
                "Probation cancelled",
                "Your probation case was cancelled"
            ),
            ProbationNotificationKind.DecisionRecorded => (
                "Probation decision recorded",
                "A decision about your probation is available"
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(notice)),
        };
        var link = new Uri(
            new Uri(personnelOrigin),
            $"/organizations/{Uri.EscapeDataString(organization.Slug)}/probation/{notice.Key.CaseId:D}"
        );
        return sender.SendAsync(
            messageId,
            address,
            subject,
            $"""
            {description} in {organization.Name}.

            Open the probation case in Umbrine:
            {link}
            """,
            cancellationToken
        );
    }
}
