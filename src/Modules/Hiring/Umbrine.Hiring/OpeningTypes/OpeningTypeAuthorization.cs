using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.OpeningTypes;

/// <summary>Checks Opening type authority independently from criterion authority.</summary>
internal sealed class OpeningTypeAuthorization(IBusinessPermissions permissions)
{
    internal async Task EnsureCanViewOpeningTypesAsync(CancellationToken cancellationToken)
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        if (
            effective.Contains(OpeningTypePermissions.Maintain)
            || effective.Contains(OpeningTypePermissions.View)
        )
            return;
        throw new AccessDeniedException();
    }

    internal async Task EnsureCanMaintainOpeningTypesAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(OpeningTypePermissions.Maintain, cancellationToken))
            throw new AccessDeniedException();
    }
}
