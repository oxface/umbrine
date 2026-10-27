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
        var admission = await access.ResolveAdmissionAsync(candidate, cancellationToken);
        if (admission is null)
            return null;

        context.Features.Set(admission);
        return TenantContext.ForTenant(new TenantId(admission.Id.ToString("D")));
    }
}
