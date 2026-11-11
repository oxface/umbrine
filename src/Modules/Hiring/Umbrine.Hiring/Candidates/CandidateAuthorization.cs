using Gloaming.ActorIdentity;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Candidates;

internal sealed class CandidateAuthorization(
    IBusinessPermissions permissions,
    IActorContextAccessor actors
)
{
    internal Guid CurrentUserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParse(actor.Id!.Value, out var id)
            ? id
            : throw new AccessDeniedException();

    internal async Task EnsureCanViewCandidatesAsync(CancellationToken cancellationToken)
    {
        if (!CanViewCandidates(await permissions.ListMineAsync(cancellationToken)))
            throw new AccessDeniedException();
    }

    internal async Task EnsureCanMaintainCandidatesAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(CandidatePermissions.Maintain, cancellationToken))
            throw new AccessDeniedException();
    }

    internal async Task EnsureCanViewConsiderationsAsync(CancellationToken cancellationToken)
    {
        if (!(await GetConsiderationAccessAsync(cancellationToken)).CanView)
            throw new AccessDeniedException();
    }

    internal async Task EnsureCanMaintainConsiderationsAsync(CancellationToken cancellationToken)
    {
        if (!(await GetConsiderationAccessAsync(cancellationToken)).CanMaintain)
            throw new AccessDeniedException();
    }

    internal async Task EnsureCanDecideConsiderationsAsync(CancellationToken cancellationToken)
    {
        if (!(await GetConsiderationAccessAsync(cancellationToken)).CanDecide)
            throw new AccessDeniedException();
    }

    /// <summary>Resolves all case prerequisites once for this decision; callers still apply case ownership.</summary>
    /// <remarks>Admission is current and uncached. Retained interview access deliberately uses its separate session grant.</remarks>
    internal async Task<ConsiderationAccess> GetConsiderationAccessAsync(
        CancellationToken cancellationToken
    )
    {
        var effective = await permissions.ListMineAsync(cancellationToken);
        var canViewSources =
            CanViewCandidates(effective)
            && (
                effective.Contains(OpeningPermissions.View)
                || effective.Contains(OpeningPermissions.Maintain)
                || effective.Contains(OpeningPermissions.Review)
            );
        var canMaintain = canViewSources && effective.Contains(ConsiderationPermissions.Maintain);
        var canView =
            canViewSources && (canMaintain || effective.Contains(ConsiderationPermissions.View));
        return new(
            canView,
            canMaintain,
            canView && effective.Contains(ConsiderationPermissions.Decide),
            effective.Contains(ConsiderationPermissions.ViewAll)
        );
    }

    internal Task<bool> CanViewAllConsiderationsAsync(CancellationToken cancellationToken) =>
        permissions.IsAllowedAsync(ConsiderationPermissions.ViewAll, cancellationToken);

    private static bool CanViewCandidates(IReadOnlyList<string> effective) =>
        effective.Contains(CandidatePermissions.Maintain)
        || effective.Contains(CandidatePermissions.View);
}

internal sealed record ConsiderationAccess(
    bool CanView,
    bool CanMaintain,
    bool CanDecide,
    bool CanViewAll
);
