using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.OpeningTypes;

/// <summary>Checks Opening type authority independently from criterion authority.</summary>
internal sealed class OpeningTypeAuthorization(IBusinessPermissions permissions)
{
    internal async Task EnsureCanViewOpeningTypesAsync(CancellationToken cancellationToken)
    {
        if (
            await permissions.IsAllowedAsync(OpeningTypePermissions.Maintain, cancellationToken)
            || await permissions.IsAllowedAsync(OpeningTypePermissions.View, cancellationToken)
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
