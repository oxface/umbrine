using Gloaming.Tenancy;
using Gloaming.Tenancy.AspNetCore;
using Umbrine.Access.Contracts;

namespace Umbrine.Server;

internal sealed class OrganizationTenantResolver(IOrganizationAccess access)
    : IHttpTenantCandidateResolver
{
    public async ValueTask<TenantContext?> ResolveAsync(
        string? candidate,
        HttpContext context,
        CancellationToken cancellationToken
    )
    {
        if (candidate is null)
            return TenantContext.Tenantless();
        if (
            !Guid.TryParseExact(candidate, "D", out var id)
            || !await access.CanEnterAsync(id, cancellationToken)
        )
            return null;
        return TenantContext.ForTenant(new TenantId(id.ToString("D")));
    }
}
