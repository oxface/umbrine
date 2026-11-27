using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Persistence;

internal sealed class PersonRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public required string Slug { get; init; }
    public required PersonProfile DraftProfile { get; set; }
    public PersonProfile? RecordedProfile { get; set; }
    public string? ImportSourceKey { get; init; }
    public Guid? LinkedUserId { get; set; }
    private List<PersonRoleAssignmentRow> roleAssignments = [];
    public IReadOnlyList<PersonRoleAssignmentRow> RoleAssignments => roleAssignments.AsReadOnly();
    public Guid[] ResponsibleHrUserIds { get; set; } = [];
    public long Version { get; set; } = 1;

    internal void AddRoleAssignment(PersonRoleAssignmentRow assignment) =>
        roleAssignments.Add(assignment);
}
