namespace Umbrine.TimeReporting.Contracts;

public enum WorkEntryStatus
{
    Draft = 1,
    Submitted = 2,
    Approved = 3,
    Returned = 4,
    SourceAccepted = 5,
    LeavePending = 6,
    LeaveRejected = 7,
    AbsenceAdjustmentPending = 8,
    AbsenceAdjustmentApplied = 9,
}
