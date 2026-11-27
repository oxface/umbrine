using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Notifications;

internal static class ObjectiveNotificationEmail
{
    internal static (string Subject, string Description, string Action, string Path) For(
        GrowthNotificationKind kind,
        string objectiveSlug,
        string organizationSlug
    )
    {
        var path =
            $"/organizations/{Uri.EscapeDataString(organizationSlug)}/reviews/{Uri.EscapeDataString(objectiveSlug)}";
        return kind switch
        {
            GrowthNotificationKind.ObjectiveAgreementRequested => (
                "Objective agreement requested",
                "An assigned objective is ready for you to review",
                "Open the objective agreement in Umbrine",
                path
            ),
            GrowthNotificationKind.ObjectiveClaimSubmitted => (
                "Objective completion claim submitted",
                "An assigned objective has a completion claim ready for review",
                "Open the completion claim in Umbrine",
                path
            ),
            GrowthNotificationKind.ObjectiveAgreementReturned => (
                "Objective agreement returned",
                "Your objective agreement has been returned for revision",
                "Open your objective in Umbrine",
                $"{path}?own=true"
            ),
            GrowthNotificationKind.ObjectiveClaimReturned => (
                "Objective completion claim returned",
                "Your objective completion claim has been returned for revision",
                "Open your objective in Umbrine",
                $"{path}?own=true"
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }
}
