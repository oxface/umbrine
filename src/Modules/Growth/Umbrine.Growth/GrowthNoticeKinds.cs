using Umbrine.Growth.Contracts;

namespace Umbrine.Growth;

internal static class GrowthNoticeKinds
{
    internal const string RequestInPreparation = "review-request-preparation";
    internal const string RequestDeclined = "review-request-declined";
    internal const string RequestCancelled = "review-request-cancelled";
    internal const string ResultReleased = "review-result-released";

    internal static string StorageKind(GrowthNotificationKind kind) =>
        kind switch
        {
            GrowthNotificationKind.PreparationDue => "review-preparation",
            GrowthNotificationKind.AssessmentAssigned => "review-assessment",
            GrowthNotificationKind.AssessmentReturned => "review-assessment-return",
            GrowthNotificationKind.ConsolidationAssigned => "review-consolidation",
            GrowthNotificationKind.ApprovalRequested => "review-final-approval",
            GrowthNotificationKind.ReviewRequestReceived => "review-request-received",
            GrowthNotificationKind.ReviewRequestInPreparation => RequestInPreparation,
            GrowthNotificationKind.ReviewRequestDeclined => RequestDeclined,
            GrowthNotificationKind.ReviewRequestCancelled => RequestCancelled,
            GrowthNotificationKind.ResultReleased => ResultReleased,
            GrowthNotificationKind.ObjectiveAgreementRequested => "objective-agreement-requested",
            GrowthNotificationKind.ObjectiveClaimSubmitted => "objective-claim-submitted",
            GrowthNotificationKind.ObjectiveAgreementReturned => "objective-agreement-returned",
            GrowthNotificationKind.ObjectiveClaimReturned => "objective-claim-returned",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

    internal static GrowthNotificationKind PublishedKind(string kind) =>
        kind switch
        {
            RequestInPreparation => GrowthNotificationKind.ReviewRequestInPreparation,
            RequestDeclined => GrowthNotificationKind.ReviewRequestDeclined,
            RequestCancelled => GrowthNotificationKind.ReviewRequestCancelled,
            ResultReleased => GrowthNotificationKind.ResultReleased,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
}
