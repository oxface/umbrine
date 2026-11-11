using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings;

internal sealed class OpeningAuthorization(IBusinessPermissions permissions)
{
    internal async Task EnsureCanViewOpeningsAsync(CancellationToken cancellationToken)
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        if (
            effective.Contains(OpeningPermissions.Maintain)
            || effective.Contains(OpeningPermissions.View)
            || effective.Contains(OpeningPermissions.Review)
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
