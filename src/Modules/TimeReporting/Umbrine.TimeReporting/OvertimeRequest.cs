using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed class OvertimeRequest
{
    private OvertimeRequest() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public Guid PersonId { get; private init; }
    public string PersonName { get; private init; } = null!;
    public Guid? EntryId { get; private init; }
    public Guid? AdvanceRequestId { get; private set; }
    public DateOnly? AdjustmentMonth { get; private init; }
    public DateOnly WeekStart { get; private init; }
    public OvertimeWork Work { get; private init; } = null!;
    public decimal Hours { get; private init; }
    public string? Description { get; private init; }
    public OvertimeStatus Status { get; private set; }
    public Guid RequestedByUserId { get; private init; }
    public DateTimeOffset RequestedAt { get; private init; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecisionReason { get; private set; }
    public long Version { get; private set; } = 1;

    internal static OvertimeRequest CreateActual(
        Guid organizationId,
        Guid id,
        Guid personId,
        string personName,
        Guid entryId,
        DateOnly weekStart,
        OvertimeWork work,
        decimal hours,
        decimal requestableHours,
        string? description,
        ReportingActor requester,
        DateOnly? adjustmentMonth = null
    ) =>
        Create(
            organizationId,
            id,
            personId,
            personName,
            entryId,
            weekStart,
            work,
            hours,
            requestableHours,
            description,
            requester,
            adjustmentMonth
        );

    internal static OvertimeRequest CreateAdvance(
        Guid organizationId,
        Guid id,
        Guid personId,
        string personName,
        DateOnly weekStart,
        Guid projectId,
        string projectName,
        DateOnly workDate,
        decimal hours,
        string? description,
        ReportingActor requester
    ) =>
        Create(
            organizationId,
            id,
            personId,
            personName,
            null,
            weekStart,
            new(projectId, projectName, null, workDate, null),
            hours,
            24,
            description,
            requester,
            null
        );

    private static OvertimeRequest Create(
        Guid organizationId,
        Guid id,
        Guid personId,
        string personName,
        Guid? entryId,
        DateOnly weekStart,
        OvertimeWork work,
        decimal hours,
        decimal requestableHours,
        string? description,
        ReportingActor requester,
        DateOnly? adjustmentMonth
    )
    {
        if (hours <= 0 || hours > requestableHours || decimal.Round(hours, 2) != hours)
            throw new TimeReportingValidationException("time-reporting.overtime.hours-invalid");

        return new()
        {
            OrganizationId = organizationId,
            Id = id,
            PersonId = personId,
            PersonName = personName,
            EntryId = entryId,
            WeekStart = weekStart,
            AdjustmentMonth = adjustmentMonth,
            Work = work,
            Hours = hours,
            Description = ReadNote(description),
            Status = OvertimeStatus.Pending,
            RequestedByUserId = requester.UserId,
            RequestedAt = requester.ActedAt,
        };
    }

    internal bool Matches(RequestActualOvertime request) =>
        EntryId == request.EntryId
        && AdvanceRequestId == request.AdvanceRequestId
        && Hours == request.Hours
        && Description == ReadNote(request.Description);

    internal bool Matches(RequestAdvanceOvertime request) =>
        EntryId is null
        && Work.ProjectId == request.ProjectId
        && Work.WorkDate == request.WorkDate
        && Hours == request.Hours
        && Description == ReadNote(request.Description);

    internal bool IsApprovedAdvance => EntryId is null && Status == OvertimeStatus.Approved;

    internal bool Authorizes(Guid projectId, DateOnly workDate) =>
        IsApprovedAdvance && Work.ProjectId == projectId && Work.WorkDate == workDate;

    internal void ApplyAdvanceApproval(OvertimeRequest approval, decimal alreadyApplied)
    {
        if (
            EntryId is null
            || Status != OvertimeStatus.Pending
            || approval.OrganizationId != OrganizationId
            || approval.PersonId != PersonId
            || !approval.Authorizes(Work.ProjectId, Work.WorkDate)
            || Hours > approval.Hours - alreadyApplied
        )
            throw new TimeReportingValidationException(
                "time-reporting.overtime.advance-ineligible"
            );

        AdvanceRequestId = approval.Id;
        Status = OvertimeStatus.Approved;
        DecidedByUserId = approval.DecidedByUserId;
        DecidedAt = approval.DecidedAt;
        DecisionReason = approval.DecisionReason;
    }

    internal void Decide(DecideOvertime request, ReportingActor approver)
    {
        if (Version != request.ExpectedVersion || Status != OvertimeStatus.Pending)
            throw new OvertimeConflictException();

        var reason = ReadNote(request.Reason);
        if (
            request.Decision is not (OvertimeStatus.Approved or OvertimeStatus.Refused)
            || (request.Decision == OvertimeStatus.Refused && reason is null)
        )
            throw new TimeReportingValidationException("time-reporting.overtime.decision-invalid");

        Status = request.Decision;
        DecisionReason = reason;
        DecidedByUserId = approver.UserId;
        DecidedAt = approver.ActedAt;
        Version++;
    }

    private static string? ReadNote(string? text)
    {
        var note = text?.Trim();
        if (note is { Length: > 2000 })
            throw new TimeReportingValidationException("time-reporting.overtime.note-invalid");

        return string.IsNullOrEmpty(note) ? null : note;
    }
}
