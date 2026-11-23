namespace Umbrine.Personnel.Contracts;

public sealed record LeaveParticipant(Guid UserId, string DisplayName);

public sealed record AssignedLeave(
    AbsenceDetail Absence,
    string PersonName,
    bool CanApprove,
    bool CanCover
);

public sealed record LeaveWorkspace(
    string? PersonSlug,
    DateOnly Today,
    IReadOnlyList<AbsenceDetail> Own,
    IReadOnlyList<AssignedLeave> Assigned,
    IReadOnlyList<LeaveParticipant> Participants
);

public sealed record LeaveRequestOptions(
    IReadOnlyList<LeaveParticipant> Approvers,
    IReadOnlyList<LeaveParticipant> Coverers
);
