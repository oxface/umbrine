namespace Umbrine.Access.Contracts;

public sealed record WorkflowEmailPreference(bool EmailEnabled);

/// <summary>Reads and saves the acting member's email preference for the selected organization.</summary>
public interface IWorkflowEmailPreferences
{
    Task<WorkflowEmailPreference> GetAsync(CancellationToken cancellationToken);

    Task<WorkflowEmailPreference> SaveAsync(
        WorkflowEmailPreference preference,
        CancellationToken cancellationToken
    );
}
