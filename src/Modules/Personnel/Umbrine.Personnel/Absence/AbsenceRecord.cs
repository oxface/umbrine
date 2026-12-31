using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed class AbsenceRecord
{
    internal const int MaxDescriptionLength = 1000;

    private AbsenceRecord() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public Guid PersonId { get; private init; }
    public AbsenceKind Kind { get; private init; }
    public AbsenceStatus Status { get; private set; }
    public AbsenceWindow Period { get; private set; } = null!;
    public bool IsPaid { get; private set; }
    public string? Description { get; private init; }
    private Guid[] ApproverUserIds { get; init; } = [];
    private Guid[] ApprovedUserIds { get; set; } = [];
    private LeaveApprovalDecision[] ApprovalDecisions { get; set; } = [];
    public Guid? CoveringUserId { get; private set; }
    public AbsenceDecision? CoverageDecision { get; private set; }
    public long CoverageAssignment { get; private set; } = 1;
    public long? NotificationOutcomeVersion { get; private set; }
    public long Version { get; private set; } = 1;

    internal IReadOnlyList<Guid> Approvers => Array.AsReadOnly(ApproverUserIds);
    internal IReadOnlyList<Guid> Approvals => Array.AsReadOnly(ApprovedUserIds);
    internal IReadOnlyList<LeaveApprovalDecision> Decisions => Array.AsReadOnly(ApprovalDecisions);

    // Every account that is or was linked to the person is the requester, never an approver.
    internal static AbsenceRecord RequestLeave(
        Guid organizationId,
        Guid id,
        Guid personId,
        Guid requesterId,
        IReadOnlySet<Guid> subjectAccountIds,
        AbsenceWindow period,
        bool isPaid,
        IReadOnlyList<Guid>? approverUserIds,
        Guid coveringUserId,
        string? description
    )
    {
        period.RequireEndDate();
        if (
            approverUserIds is not { Count: > 0 }
            || approverUserIds.Distinct().Count() != approverUserIds.Count
            || approverUserIds.Any(subjectAccountIds.Contains)
        )
            throw new PersonnelValidationException("personnel.absence.approvers-invalid");

        if (coveringUserId == requesterId)
            throw new PersonnelValidationException("personnel.absence.coverer-invalid");

        var normalizedDescription = description?.Trim();
        if (normalizedDescription is { Length: > MaxDescriptionLength })
            throw new PersonnelValidationException("personnel.absence.description-too-long");

        return new()
        {
            OrganizationId = organizationId,
            Id = id,
            PersonId = personId,
            Kind = AbsenceKind.Leave,
            Status = AbsenceStatus.Pending,
            Period = period,
            IsPaid = isPaid,
            ApproverUserIds = approverUserIds.ToArray(),
            CoveringUserId = coveringUserId,
            Description = string.IsNullOrEmpty(normalizedDescription)
                ? null
                : normalizedDescription,
        };
    }

    internal static AbsenceRecord ReportSickness(
        Guid organizationId,
        Guid id,
        Guid personId,
        AbsenceWindow period,
        bool isPaid
    ) =>
        new()
        {
            OrganizationId = organizationId,
            Id = id,
            PersonId = personId,
            Kind = AbsenceKind.Sickness,
            Status = AbsenceStatus.Reported,
            Period = period,
            IsPaid = isPaid,
        };

    internal bool IsApprover(Guid userId) => ApproverUserIds.Contains(userId);

    internal void DecideLeave(Guid userId, DecideLeave request, DateTimeOffset decidedAt)
    {
        if (!IsApprover(userId))
            throw new AbsenceNotFoundException();

        EnsureVersionMatches(request.ExpectedVersion);
        EnsurePendingLeave();
        if (ApprovedUserIds.Contains(userId))
            throw new PersonnelConflictException();

        var description = request.Description?.Trim();
        if (description is { Length: > MaxDescriptionLength })
            throw new PersonnelValidationException(
                "personnel.absence.decision-description-too-long"
            );

        if (request.Decision == AbsenceDecision.Declined && string.IsNullOrEmpty(description))
            throw new PersonnelValidationException(
                "personnel.absence.rejection-description-required"
            );

        switch (request.Decision)
        {
            case AbsenceDecision.Accepted:
                ApprovedUserIds = [.. ApprovedUserIds, userId];
                ConfirmWhenReady();
                break;
            case AbsenceDecision.Declined:
                Status = AbsenceStatus.Rejected;
                break;
            default:
                throw new PersonnelValidationException("personnel.absence.decision-invalid");
        }

        ApprovalDecisions =
        [
            .. ApprovalDecisions,
            new(
                userId,
                request.Decision,
                string.IsNullOrEmpty(description) ? null : description,
                decidedAt
            ),
        ];
        Version++;
        if (Status is AbsenceStatus.Confirmed or AbsenceStatus.Rejected)
            NotificationOutcomeVersion = Version;
    }

    internal void DecideCoverage(Guid userId, AbsenceDecision decision, long expectedVersion)
    {
        if (CoveringUserId != userId)
            throw new AbsenceNotFoundException();

        EnsureVersionMatches(expectedVersion);
        EnsurePendingLeave();
        if (CoverageDecision is not null)
            throw new PersonnelConflictException();
        if (!Enum.IsDefined(decision))
            throw new PersonnelValidationException("personnel.absence.decision-invalid");

        CoverageDecision = decision;
        ConfirmWhenReady();
        Version++;
        if (Status == AbsenceStatus.Confirmed || decision == AbsenceDecision.Declined)
            NotificationOutcomeVersion = Version;
    }

    internal void ChangeCoverer(
        Guid? personUserId,
        Guid replacementUserId,
        bool replacementIsActive,
        long expectedVersion
    )
    {
        EnsureVersionMatches(expectedVersion);
        EnsurePendingLeave();
        if (CoverageDecision != AbsenceDecision.Declined)
            throw new PersonnelConflictException();

        if (
            !replacementIsActive
            || replacementUserId == personUserId
            || replacementUserId == CoveringUserId
        )
            throw new PersonnelValidationException("personnel.absence.coverer-invalid");

        CoveringUserId = replacementUserId;
        CoverageDecision = null;
        CoverageAssignment++;
        NotificationOutcomeVersion = null;
        Version++;
    }

    internal void CancelLeave(DateOnly today, long expectedVersion)
    {
        if (Kind != AbsenceKind.Leave)
            throw new AbsenceNotFoundException();

        EnsureVersionMatches(expectedVersion);
        if (
            Status is not (AbsenceStatus.Pending or AbsenceStatus.Confirmed)
            || Period.StartOn <= today
        )
            throw new PersonnelConflictException();

        Status = AbsenceStatus.Cancelled;
        Version++;
        NotificationOutcomeVersion = Version;
    }

    internal bool CorrectSickness(AbsenceWindow period, bool isPaid)
    {
        if (Kind != AbsenceKind.Sickness)
            throw new AbsenceNotFoundException();

        if (Period == period && IsPaid == isPaid)
            return false;

        Period = period;
        IsPaid = isPaid;
        Version++;
        return true;
    }

    internal void EnsureVersionMatches(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new PersonnelConflictException();
    }

    private void EnsurePendingLeave()
    {
        if (Kind != AbsenceKind.Leave || Status != AbsenceStatus.Pending)
            throw new PersonnelConflictException();
    }

    private void ConfirmWhenReady()
    {
        if (
            ApprovedUserIds.Length == ApproverUserIds.Length
            && CoverageDecision == AbsenceDecision.Accepted
        )
            Status = AbsenceStatus.Confirmed;
    }
}
