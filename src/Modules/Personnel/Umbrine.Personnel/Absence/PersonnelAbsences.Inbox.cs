using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences
{
    async Task<IReadOnlyList<LeaveInboxItem>> ILeaveInbox.ListAsync(
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var assigned = await ListAssignedLeaveAsync(
            UserId,
            grants.Contains(AbsencePermissions.Approve),
            cancellationToken
        );

        return assigned.SelectMany(ToInboxItems).ToArray();
    }

    public async Task<LeaveInboxDetails> GetDetailsAsync(
        Guid absenceId,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var assigned = await ListAssignedLeaveAsync(
            UserId,
            grants.Contains(AbsencePermissions.Approve),
            cancellationToken,
            absenceId
        );
        var assignment = assigned.SingleOrDefault() ?? throw new AbsenceNotFoundException();
        var participants = await GetParticipantsAsync([assignment.Absence], cancellationToken);

        return new(assignment, participants);
    }

    private static IEnumerable<LeaveInboxItem> ToInboxItems(AssignedLeave assignment)
    {
        if (assignment.CanApprove)
            yield return ToInboxItem(assignment, LeaveInboxAction.ApproveLeave);

        if (assignment.CanCover)
            yield return ToInboxItem(assignment, LeaveInboxAction.RespondToLeaveCoverage);
    }

    private static LeaveInboxItem ToInboxItem(AssignedLeave assignment, LeaveInboxAction action) =>
        new(
            assignment.Absence.Id,
            action,
            assignment.PersonName,
            assignment.Absence.Period.StartOn,
            assignment.Absence.Period.EndOn
        );
}
