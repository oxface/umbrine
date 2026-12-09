namespace Umbrine.Hiring;

/// <summary>
/// Every workflow notice kind emitted by <c>HiringNotices</c>, including kinds raised only under some
/// conditions.
/// </summary>
/// <remarks>
/// Add a constant here whenever the source can emit another kind, and give the kind an email
/// subject in the server's workflow notice delivery. Architecture tests fail when a kind has no
/// subject, because delivery skips a notice whose kind has none.
/// </remarks>
public static class HiringNoticeKinds
{
    public const string OpeningReview = "hiring.opening-review";
    public const string OpeningPrepare = "hiring.opening-prepare";
    public const string OpeningReviewed = "hiring.opening-reviewed";
    public const string InterviewAssigned = "hiring.interview-assigned";
    public const string FeedbackRequested = "hiring.feedback-requested";
    public const string DecisionRequested = "hiring.decision-requested";
    public const string DecisionReady = "hiring.decision-ready";
    public const string CorrectionReview = "hiring.correction-review";
}
