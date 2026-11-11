using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Hiring.Interviewers;

internal sealed class InterviewerAuthorization(IBusinessPermissions permissions)
{
    internal async Task EnsureCanViewAsync(CancellationToken cancellationToken)
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        if (
            !effective.Contains(InterviewerPermissions.View)
            && !effective.Contains(InterviewerPermissions.Maintain)
        )
            throw new AccessDeniedException();
    }

    internal async Task EnsureCanMaintainAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(InterviewerPermissions.Maintain, cancellationToken))
            throw new AccessDeniedException();
    }
}
