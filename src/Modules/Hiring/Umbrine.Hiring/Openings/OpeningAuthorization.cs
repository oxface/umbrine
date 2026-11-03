using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings;

internal sealed class OpeningAuthorization(IBusinessPermissions permissions)
{
    internal async Task EnsureCanViewOpeningsAsync(CancellationToken cancellationToken)
    {
        if (
            await permissions.IsAllowedAsync(OpeningPermissions.Maintain, cancellationToken)
            || await permissions.IsAllowedAsync(OpeningPermissions.View, cancellationToken)
            || await permissions.IsAllowedAsync(OpeningPermissions.Review, cancellationToken)
        )
            return;
        throw new AccessDeniedException();
    }

    internal Task<bool> CanReviewAsync(CancellationToken cancellationToken) =>
        permissions.IsAllowedAsync(OpeningPermissions.Review, cancellationToken);

    internal async Task EnsureCanMaintainOpeningsAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(OpeningPermissions.Maintain, cancellationToken))
            throw new AccessDeniedException();
    }
}
