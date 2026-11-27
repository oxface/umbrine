using Gloaming.ActorIdentity;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Availability;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class AccessAuthorization(
    IActorContextAccessor actors,
    ITenantContextAccessor tenants,
    TimeProvider clock
)
{
    internal Guid UserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParseExact(actor.Id!.Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();

    internal async Task<MembershipRow> RequireGrantAdministratorAsync(
        AccessDbContext db,
        CancellationToken cancellationToken
    )
    {
        var member = await RequireMemberAsync(db, cancellationToken);
        return member.CanManageBusinessGrants ? member : throw new AccessDeniedException();
    }

    internal async Task<MembershipRow> RequireAdministratorAsync(
        AccessDbContext db,
        CancellationToken cancellationToken
    )
    {
        var member = await RequireMemberAsync(db, cancellationToken);
        return member.CanAdminister ? member : throw new AccessDeniedException();
    }

    internal async Task<MembershipRow> RequireMemberAsync(
        AccessDbContext db,
        CancellationToken cancellationToken
    )
    {
        var tenant = Guid.TryParseExact(tenants.Current.RequireTenant().Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();
        var user = UserId;
        var suspended = db.SuspendedOrganizations();
        var member = await db
            .Memberships.AsNoTracking()
            .ActiveAt(clock.GetUtcNow())
            .SingleOrDefaultAsync(
                x =>
                    x.OrganizationId == tenant
                    && x.UserId == user
                    && !suspended.Contains(x.OrganizationId),
                cancellationToken
            );
        return member ?? throw new AccessDeniedException();
    }
}
