namespace Umbrine.TimeReporting;

/// <summary>
/// The organization's capacity and all accepted absence, correction reviews, and relevant
/// overtime decisions for the person and month being closed. Collect these facts in the same
/// consistency boundary as closure.
/// </summary>
internal sealed record MonthlyClosureFacts
{
    public MonthlyClosureFacts(
        decimal expectedHours,
        decimal acceptedAbsenceHours,
        bool otherRequiredReviewsComplete,
        bool requiredOvertimeDecisionsComplete,
        decimal pendingLeaveHours = 0,
        bool hasUnmappedAbsence = false
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(expectedHours);
        ArgumentOutOfRangeException.ThrowIfNegative(acceptedAbsenceHours);
        ArgumentOutOfRangeException.ThrowIfNegative(pendingLeaveHours);

        ExpectedHours = expectedHours;
        AcceptedAbsenceHours = acceptedAbsenceHours;
        OtherRequiredReviewsComplete = otherRequiredReviewsComplete;
        RequiredOvertimeDecisionsComplete = requiredOvertimeDecisionsComplete;
        PendingLeaveHours = pendingLeaveHours;
        HasUnmappedAbsence = hasUnmappedAbsence;
    }

    public decimal ExpectedHours { get; }
    public decimal AcceptedAbsenceHours { get; }
    public bool OtherRequiredReviewsComplete { get; }
    public bool RequiredOvertimeDecisionsComplete { get; }
    public decimal PendingLeaveHours { get; }
    public bool HasUnmappedAbsence { get; }
}
