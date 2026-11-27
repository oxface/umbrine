namespace Umbrine.Access.Persistence;

internal sealed class WorkflowEmailPreferenceRow
{
    public Guid OrganizationId { get; init; }
    public Guid UserId { get; init; }
    public bool EmailEnabled { get; init; }
}
