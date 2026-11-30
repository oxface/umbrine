using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Persistence;

internal sealed class EmploymentPeriodRow
{
    private EmploymentPeriodRow() { }

    internal EmploymentPeriodRow(Guid organizationId, Guid personId, Guid id, DateOnly startOn)
    {
        OrganizationId = organizationId;
        PersonId = personId;
        Id = id;
        StartOn = startOn;
    }

    internal static EmploymentPeriodRow FromConfirmedHire(
        Guid organizationId,
        Guid personId,
        Guid id,
        ConfirmedHireSource source
    ) => new(organizationId, personId, id, source.StartOn) { SourceId = source.SourceId };

    internal static EmploymentPeriodRow FromVerifiedRecord(
        Guid organizationId,
        Guid personId,
        RecordExistingEmployment record
    ) =>
        new(organizationId, personId, record.RecordId, record.StartOn)
        {
            ExistingSource = record.Source,
        };

    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid PersonId { get; init; }
    public Guid? SourceId { get; private init; }
    public ExistingEmploymentSource? ExistingSource { get; private set; }
    public DateOnly? OriginalVerifiedStartOn { get; private set; }
    public ExistingEmploymentSource? OriginalVerifiedSource { get; private set; }
    public DateOnly StartOn { get; private set; }
    public DateOnly? ConfirmedStartOn { get; private set; }
    public DateOnly? EndOn { get; private set; }
    public DepartureReason? DepartureReason { get; private set; }

    internal void CorrectVerifiedFacts(VerifiedEmploymentFacts facts)
    {
        OriginalVerifiedStartOn ??= StartOn;
        OriginalVerifiedSource ??= ExistingSource;
        StartOn = facts.StartOn;
        ExistingSource = facts.Source;
    }

    internal void RescheduleJoining(DateOnly date)
    {
        if (EndOn.HasValue)
            throw new PersonnelConflictException();

        ConfirmedStartOn ??= StartOn;
        StartOn = date;
    }

    internal void RescheduleEnd(DateOnly date)
    {
        if (!EndOn.HasValue)
            throw new PersonnelConflictException();
        if (date < StartOn)
            throw new PersonnelValidationException("personnel.employment.end-before-start");

        EndOn = date;
    }

    internal EmploymentEndRecordedV1 RecordEnd(RecordEmploymentEnd request)
    {
        if (EndOn.HasValue)
            throw new PersonnelConflictException();

        if (request.EndOn < StartOn || request.EndOn == default)
            throw new PersonnelValidationException("personnel.employment.end-before-start");

        if (!Enum.IsDefined(request.DepartureReason))
            throw new PersonnelValidationException("personnel.employment.end-reason-required");

        var note = request.Note?.Trim();
        if (note is { Length: > 2000 })
            throw new PersonnelValidationException("personnel.employment.end-note-too-long");

        EndOn = request.EndOn;
        DepartureReason = request.DepartureReason;
        return new(Id, request.EndOn, string.IsNullOrEmpty(note) ? null : note, DepartureReason);
    }
}
