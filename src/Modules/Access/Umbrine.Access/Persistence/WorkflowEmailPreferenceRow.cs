namespace Umbrine.Access.Persistence;

internal sealed class WorkflowEmailPreferenceRow
{
    public Guid OrganizationId { get; init; }
    public Guid UserId { get; init; }
    public bool EmailEnabled { get; init; }

    // Set when email is re-enabled; activity while it was disabled stays in-app only.
    public DateTimeOffset? EmailEnabledSince { get; init; }
}
