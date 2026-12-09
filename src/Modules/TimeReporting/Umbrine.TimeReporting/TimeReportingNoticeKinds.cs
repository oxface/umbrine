namespace Umbrine.TimeReporting;

/// <summary>
/// Every workflow notice kind emitted by <c>TimeReportingOperations</c>, including kinds raised only under some
/// conditions.
/// </summary>
/// <remarks>
/// Add a constant here whenever the source can emit another kind, and give the kind an email
/// subject in the server's workflow notice delivery. Architecture tests fail when a kind has no
/// subject, because delivery skips a notice whose kind has none.
/// </remarks>
public static class TimeReportingNoticeKinds
{
    public const string Review = "time.review";
    public const string ReviewDesignation = "time.review-designation";
    public const string Approved = "time.approved";
    public const string Returned = "time.returned";
    public const string CorrectionReview = "time.correction-review";
    public const string CorrectionApproved = "time.correction-approved";
    public const string CorrectionReturned = "time.correction-returned";
    public const string AdvanceOvertimeReview = "time.advance-overtime-review";
    public const string OvertimeReview = "time.overtime-review";
    public const string OvertimeApproved = "time.overtime-approved";
    public const string OvertimeRefused = "time.overtime-refused";
    public const string OvertimeApproverReassignment = "time.overtime-approver-reassignment";
    public const string AbsenceAdjustmentReview = "time.absence-adjustment-review";
    public const string AbsenceAdjustmentApplied = "time.absence-adjustment-applied";
    public const string WeeklyDeadline = "time.weekly-deadline";
    public const string MonthlyDeadline = "time.monthly-deadline";
    public const string MonthClosed = "time.month-closed";
}
