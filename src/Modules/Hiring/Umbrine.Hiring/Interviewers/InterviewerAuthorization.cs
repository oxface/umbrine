using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Hiring.Interviewers;

internal sealed class InterviewerAuthorization(IBusinessPermissions permissions)
{
    /// <summary>The Opening-history action whose snapshot records pool membership and registry-derived coverage.</summary>
    /// <remarks>Its details follow the live pool read's audience and require registry viewing.</remarks>
    internal const string PoolHistoryAction = "opening.interviewer-pool-saved";

    internal async Task EnsureCanViewAsync(CancellationToken cancellationToken)
    {
        if (!await CanViewAsync(cancellationToken))
            throw new AccessDeniedException();
    }

    /// <summary>Returns whether the caller currently holds registry viewing or maintenance authority.</summary>
    internal async Task<bool> CanViewAsync(CancellationToken cancellationToken)
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        return effective.Contains(InterviewerPermissions.View)
            || effective.Contains(InterviewerPermissions.Maintain);
    }

    internal async Task EnsureCanMaintainAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(InterviewerPermissions.Maintain, cancellationToken))
            throw new AccessDeniedException();
    }
}
