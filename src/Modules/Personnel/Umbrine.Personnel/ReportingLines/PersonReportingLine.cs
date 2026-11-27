using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.ReportingLines;

internal sealed class PersonReportingLine
{
    private PersonReportingLine() { }

    internal PersonReportingLine(
        Guid organizationId,
        Guid personId,
        Guid managerId,
        ReportingLineDates dates,
        PersonReportingLinePeriod? predecessor,
        string? importSourceKey = null
    )
    {
        OrganizationId = organizationId;
        PersonId = personId;
        Id = Guid.CreateVersion7();
        ImportSourceKey = importSourceKey;
        ManagerId = managerId;
        StartsOn = dates.StartsOn;
        EndsOn = dates.EndsOn;
        PreviousPeriodId = predecessor?.Id;
        PreviousEndsOn = predecessor?.EndsOn;
    }

    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid Id { get; private set; }
    public string? ImportSourceKey { get; private set; }
    public Guid ManagerId { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public DateOnly? EndsOn { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public Guid? PreviousPeriodId { get; private set; }
    public DateOnly? PreviousEndsOn { get; private set; }

    internal ReportingLineDates Dates => new(StartsOn, EndsOn);

    internal void CorrectImportedPeriod(Guid targetId, DateOnly? endsOn)
    {
        ManagerId = targetId;
        EndsOn = endsOn;
    }

    internal void SetEnd(DateOnly? endsOn) => EndsOn = endsOn;

    internal void Cancel(DateTimeOffset at) => CancelledAt = at;

    internal PersonReportingLinePeriod Describe(ReportingPerson manager) =>
        new(Id, manager, StartsOn, EndsOn, CancelledAt);
}
