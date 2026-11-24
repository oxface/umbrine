using Umbrine.Personnel.Contracts;

namespace Umbrine.TimeReporting;

internal sealed class LeaveReportingEntry
{
    private LeaveReportingEntry() { }

    internal LeaveReportingEntry(Guid organizationId, ReportableAbsence source)
    {
        OrganizationId = organizationId;
        Id = source.Id;
        PersonId = source.PersonId;
        StartsOn = source.Period.StartOn;
        EndsOn = source.Period.EndOn!.Value;
        RecordedHours = source.Period.Hours;
        IsPaid = source.IsPaid;
        Apply(source);
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid PersonId { get; private set; }
    public AbsenceStatus Status { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public DateOnly EndsOn { get; private set; }
    public decimal? RecordedHours { get; private set; }
    public bool IsPaid { get; private set; }
    public long Version { get; private set; }

    internal void Apply(ReportableAbsence source)
    {
        if (source.Version <= Version)
            return;

        Status = source.Status switch
        {
            AbsenceStatus.Pending
            or AbsenceStatus.Confirmed
            or AbsenceStatus.Rejected
            or AbsenceStatus.Cancelled => source.Status,
            _ => throw new ArgumentException(
                "A reporting leave entry requires a planned leave state.",
                nameof(source)
            ),
        };
        Version = source.Version;
    }
}
