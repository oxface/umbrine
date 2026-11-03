using Gloaming.ActorIdentity;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.InterviewContent;

/// <summary>Checks interview content permissions for the current organization and identifies the human author.</summary>
internal sealed class InterviewContentAuthorization(
    IBusinessPermissions permissions,
    IActorContextAccessor actors
)
{
    internal Guid CurrentUserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParse(actor.Id!.Value, out var userId)
            ? userId
            : throw new AccessDeniedException();

    /// <summary>Requires interview content viewing or maintenance authority; technical administration grants neither.</summary>
    internal async Task EnsureCanViewContentAsync(CancellationToken cancellationToken)
    {
        if (
            await permissions.IsAllowedAsync(
                InterviewContentPermissions.Maintain,
                cancellationToken
            )
            || await permissions.IsAllowedAsync(InterviewContentPermissions.View, cancellationToken)
        )
            return;
        throw new AccessDeniedException();
    }

    /// <summary>Requires interview content maintenance authority, including proposal adoption and publication.</summary>
    internal async Task EnsureCanMaintainContentAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                InterviewContentPermissions.Maintain,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }
}
