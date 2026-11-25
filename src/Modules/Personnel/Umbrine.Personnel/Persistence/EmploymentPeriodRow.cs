using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Persistence;

internal sealed class EmploymentPeriodRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid PersonId { get; init; }
    public Guid SourceId { get; init; }
    public DateOnly StartOn { get; init; }
    public DateOnly? EndOn { get; private set; }
    public DepartureReason? DepartureReason { get; private set; }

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
