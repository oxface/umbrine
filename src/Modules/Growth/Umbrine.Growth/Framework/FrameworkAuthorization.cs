using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Framework;

internal sealed class FrameworkAuthorization(IBusinessPermissions permissions)
{
    internal async Task EnsureCanViewFrameworkAsync(CancellationToken cancellationToken)
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        if (
            !effective.Contains(GrowthPermissions.ViewFramework)
            && !effective.Contains(GrowthPermissions.MaintainFramework)
        )
            throw new AccessDeniedException();
    }

    internal async Task EnsureCanMaintainFrameworkAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                GrowthPermissions.MaintainFramework,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }
}
