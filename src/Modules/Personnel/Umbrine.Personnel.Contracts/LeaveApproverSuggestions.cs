namespace Umbrine.Personnel.Contracts;

public sealed record LeaveApproverSuggestion(
    Guid UserId,
    string DisplayName,
    IReadOnlyList<string> ProjectNames
);

public sealed record LeaveProjectManager(Guid PersonId, string ProjectName);

/// <summary>Returns manager designations for projects assigned to the specified person during the leave window.</summary>
public interface ILeaveProjectManagerDirectory
{
    Task<IReadOnlyList<LeaveProjectManager>> ListAsync(
        Guid personId,
        DateOnly startOn,
        DateOnly endOn,
        CancellationToken cancellationToken
    );
}
