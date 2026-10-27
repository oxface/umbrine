using Microsoft.AspNetCore.Routing;
using Umbrine.Access.Contracts;

namespace Umbrine.Server.Endpoints.Access;

internal sealed class CanonicalOrganizationAddress(LinkGenerator links) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var http = context.HttpContext;
        var organization =
            http.Features.Get<OrganizationAdmission>()
            ?? throw new InvalidOperationException(
                "Organization admission must precede canonical routing."
            );
        if (
            string.Equals(
                http.Request.RouteValues["organizationSlug"] as string,
                organization.Slug,
                StringComparison.Ordinal
            )
        )
            return next(context);

        var values = new RouteValueDictionary(http.Request.RouteValues)
        {
            ["organizationSlug"] = organization.Slug,
        };
        var name = http.GetEndpoint()!.Metadata.GetMetadata<IEndpointNameMetadata>()!.EndpointName;
        var path =
            links.GetPathByName(http, name, values)
            ?? throw new InvalidOperationException(
                "Cannot generate the canonical organization address."
            );
        // Addresses can change again, and admission must be checked for every visit.
        http.Response.Headers.CacheControl = "no-store";
        return ValueTask.FromResult<object?>(
            Results.Redirect(path + http.Request.QueryString, preserveMethod: true)
        );
    }
}
