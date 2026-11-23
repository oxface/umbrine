namespace Umbrine.Personnel.Contracts;

public enum LeaveInboxAction
{
    ApproveLeave = 1,
    RespondToLeaveCoverage = 2,
}

public sealed record LeaveInboxItem(
    Guid AbsenceId,
    LeaveInboxAction Action,
    string PersonName,
    DateOnly StartOn,
    DateOnly? EndOn
);

public sealed record LeaveInboxDetails(
    AssignedLeave Assignment,
    IReadOnlyList<LeaveParticipant> Participants
);

/// <summary>Projects currently actionable leave responsibilities for the admitted member.</summary>
public interface ILeaveInbox
{
    /// <summary>Lists each pending approval or coverage obligation without private leave notes.</summary>
    Task<IReadOnlyList<LeaveInboxItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Rechecks whether the caller has pending work on the leave before disclosing its details.</summary>
    Task<LeaveInboxDetails> GetDetailsAsync(Guid absenceId, CancellationToken cancellationToken);
}
