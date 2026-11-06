using Gloaming.ActorIdentity;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;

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
        if (
            await permissions.IsAllowedAsync(CandidatePermissions.Maintain, cancellationToken)
            || await permissions.IsAllowedAsync(CandidatePermissions.View, cancellationToken)
        )
            return;
        throw new AccessDeniedException();
    }

    internal async Task EnsureCanMaintainCandidatesAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(CandidatePermissions.Maintain, cancellationToken))
            throw new AccessDeniedException();
    }

    internal async Task EnsureCanViewConsiderationsAsync(CancellationToken cancellationToken)
    {
        await EnsureCanViewCandidatesAsync(cancellationToken);
        if (
            await permissions.IsAllowedAsync(ConsiderationPermissions.Maintain, cancellationToken)
            || await permissions.IsAllowedAsync(ConsiderationPermissions.View, cancellationToken)
        )
            return;
        throw new AccessDeniedException();
    }

    internal async Task EnsureCanMaintainConsiderationsAsync(CancellationToken cancellationToken)
    {
        await EnsureCanViewCandidatesAsync(cancellationToken);
        if (!await permissions.IsAllowedAsync(ConsiderationPermissions.Maintain, cancellationToken))
            throw new AccessDeniedException();
    }

    internal async Task EnsureCanDecideConsiderationsAsync(CancellationToken cancellationToken)
    {
        await EnsureCanViewConsiderationsAsync(cancellationToken);
        if (!await permissions.IsAllowedAsync(ConsiderationPermissions.Decide, cancellationToken))
            throw new AccessDeniedException();
    }

    internal Task<bool> CanViewAllConsiderationsAsync(CancellationToken cancellationToken) =>
        permissions.IsAllowedAsync(ConsiderationPermissions.ViewAll, cancellationToken);
}
