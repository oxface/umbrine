using Umbrine.Access.Contracts;
using Umbrine.Hosting.Email;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Notifications;

internal static class LeaveNotificationEmail
{
    internal static Task<bool> SendAsync(
        ManagedEmailSender sender,
        string employeeOrigin,
        NotificationOrganization organization,
        string address,
        string messageId,
        LeaveNotification notice,
        CancellationToken cancellationToken
    )
    {
        var (subject, description, view) = notice.Key.Kind switch
        {
            LeaveNotificationKind.ApprovalRequested => (
                "Planned leave approval requested",
                "A planned leave request needs your decision",
                "approval"
            ),
            LeaveNotificationKind.CoverageRequested => (
                "Planned leave coverage requested",
                "A colleague asked you to cover their planned leave",
                "coverage"
            ),
            LeaveNotificationKind.LeaveConfirmed => (
                "Planned leave confirmed",
                "Your planned leave is confirmed",
                "own"
            ),
            LeaveNotificationKind.LeaveRejected => (
                "Planned leave rejected",
                "Your planned leave request was rejected",
                "own"
            ),
            LeaveNotificationKind.CoverageDeclined => (
                "Planned leave needs a new covering colleague",
                "Your covering colleague declined your request",
                "own"
            ),
            LeaveNotificationKind.LeaveCancelled => (
                "Planned leave cancelled",
                "A planned leave request you were assigned to was cancelled",
                "cancelled"
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(notice)),
        };
        var path =
            $"/organizations/{Uri.EscapeDataString(organization.Slug)}/leave?absence={notice.Key.AbsenceId:D}&view={view}";
        var link = new Uri(new Uri(employeeOrigin), path);
        return sender.SendAsync(
            messageId,
            address,
            subject,
            $"""
            {description} in {organization.Name}.

            Open the leave record in Umbrine:
            {link}
            """,
            cancellationToken
        );
    }
}
