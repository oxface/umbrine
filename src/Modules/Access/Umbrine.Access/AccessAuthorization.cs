using Gloaming.ActorIdentity;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class AccessAuthorization(
    IActorContextAccessor actors,
    ITenantContextAccessor tenants
)
{
    internal Guid UserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParseExact(actor.Id!.Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();

    internal async Task<MembershipRow> RequireGrantAdministratorAsync(
        AccessDbContext db,
        CancellationToken token
    )
    {
        var member = await RequireMemberAsync(db, false, token);
        return member.CanManageBusinessGrants ? member : throw new AccessDeniedException();
    }

    internal async Task<MembershipRow> RequireMemberAsync(
        AccessDbContext db,
        bool administrator,
        CancellationToken cancellationToken
    )
    {
        var tenant = Guid.TryParseExact(tenants.Current.RequireTenant().Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();
        var user = UserId;
        var member = await db
            .Memberships.AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.OrganizationId == tenant && x.UserId == user && x.IsActive,
                cancellationToken
            );
        return member is not null && (!administrator || member.CanAdminister)
            ? member
            : throw new AccessDeniedException();
    }
}
