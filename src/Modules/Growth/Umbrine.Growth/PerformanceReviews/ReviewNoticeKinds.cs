using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal static class ReviewNoticeKinds
{
    internal const string RequestInPreparation = "review-request-preparation";
    internal const string RequestDeclined = "review-request-declined";
    internal const string RequestCancelled = "review-request-cancelled";
    internal const string ResultReleased = "review-result-released";

    internal static string StorageKind(ReviewNotificationKind kind) =>
        kind switch
        {
            ReviewNotificationKind.PreparationDue => "review-preparation",
            ReviewNotificationKind.AssessmentAssigned => "review-assessment",
            ReviewNotificationKind.AssessmentReturned => "review-assessment-return",
            ReviewNotificationKind.ConsolidationAssigned => "review-consolidation",
            ReviewNotificationKind.ApprovalRequested => "review-final-approval",
            ReviewNotificationKind.ReviewRequestReceived => "review-request-received",
            ReviewNotificationKind.ReviewRequestInPreparation => RequestInPreparation,
            ReviewNotificationKind.ReviewRequestDeclined => RequestDeclined,
            ReviewNotificationKind.ReviewRequestCancelled => RequestCancelled,
            ReviewNotificationKind.ResultReleased => ResultReleased,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

    internal static ReviewNotificationKind PublishedKind(string kind) =>
        kind switch
        {
            RequestInPreparation => ReviewNotificationKind.ReviewRequestInPreparation,
            RequestDeclined => ReviewNotificationKind.ReviewRequestDeclined,
            RequestCancelled => ReviewNotificationKind.ReviewRequestCancelled,
            ResultReleased => ReviewNotificationKind.ResultReleased,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
}
