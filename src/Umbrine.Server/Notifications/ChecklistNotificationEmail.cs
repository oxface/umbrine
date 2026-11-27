using Umbrine.Access.Contracts;
using Umbrine.Hosting.Email;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Notifications;

internal static class ChecklistNotificationEmail
{
    internal static Task<bool> SendAsync(
        ManagedEmailSender sender,
        string employeeOrigin,
        NotificationOrganization organization,
        string address,
        string messageId,
        ChecklistNotification notice,
        CancellationToken cancellationToken
    )
    {
        var kind = notice.Key.Purpose == ChecklistPurpose.Onboarding ? "onboarding" : "offboarding";
        var subject =
            notice.Key.Purpose == ChecklistPurpose.Onboarding
                ? "Onboarding activity assigned"
                : "Offboarding activity assigned";
        var link = new Uri(
            new Uri(employeeOrigin),
            $"/organizations/{Uri.EscapeDataString(organization.Slug)}/inbox?checklist={kind}&activity={notice.Key.ActivityId:D}"
        );
        return sender.SendAsync(
            messageId,
            address,
            subject,
            $"""
            You have a pending {kind} activity in {organization.Name}.

            Open your assigned activity in Umbrine:
            {link}
            """,
            cancellationToken
        );
    }
}
