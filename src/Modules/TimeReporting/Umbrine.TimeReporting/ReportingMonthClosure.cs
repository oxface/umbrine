using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed class ReportingMonthClosure
{
    private ReportingMonthClosure() { }

    public Guid OrganizationId { get; private init; }
    public Guid PersonId { get; private init; }
    public DateOnly MonthStart { get; private init; }
    public Guid ClosedByUserId { get; private init; }
    public DateTimeOffset ClosedAt { get; private init; }
    public decimal ExpectedHours { get; private init; }
    public decimal ApprovedWorkHours { get; private init; }
    public decimal AcceptedAbsenceHours { get; private init; }
    public decimal ProvisionalLeaveHours { get; private init; }
    public ClosedAbsenceBasis? AbsenceBasis { get; private init; }
    public ClosedAbsenceReport[] Absences { get; private init; } = [];

    public static ReportingMonthClosure Capture(
        PersonReportingMonth month,
        MonthlyClosureFacts facts,
        IReadOnlyList<TimeEntry> absences,
        bool countPendingLeave,
        ReportingActor coordinator,
        ClosedAbsenceBasis absenceBasis
    )
    {
        month.Close(facts, coordinator, countPendingLeave);
        var readiness = month.Assess(facts);
        return new()
        {
            OrganizationId = month.OrganizationId,
            PersonId = month.PersonId,
            MonthStart = month.Month.FirstDate,
            ClosedByUserId = coordinator.UserId,
            ClosedAt = DateTimeOffset.FromUnixTimeMilliseconds(
                coordinator.ActedAt.ToUnixTimeMilliseconds()
            ),
            ExpectedHours = readiness.ExpectedHours,
            ApprovedWorkHours = readiness.ApprovedWorkHours,
            AcceptedAbsenceHours = readiness.AcceptedAbsenceHours,
            ProvisionalLeaveHours = countPendingLeave ? readiness.PendingLeaveHours : 0,
            AbsenceBasis = absenceBasis,
            Absences = absences
                .Select(entry => ClosedAbsenceReport.Capture(entry, countPendingLeave))
                .ToArray(),
        };
    }

    public ReportingMonthClosing ToClosing() =>
        new(ClosedAt, ClosedByUserId, ProvisionalLeaveHours);
}
