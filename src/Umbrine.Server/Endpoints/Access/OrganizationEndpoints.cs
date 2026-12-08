using Gloaming.Tenancy.AspNetCore;
using Umbrine.Access.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class OrganizationEndpoints
{
    internal static RouteGroupBuilder Map(RouteGroupBuilder api)
    {
        var global = api.MapGroup("/organizations").AllowTenantless().WithTags("Organizations");
        global
            .MapGet("", (IOrganizationAccess access, CancellationToken token) =>
                access.ListAsync(token)
            )
            .WithName("ListOrganizations");
        global
            .MapPost(
                "",
                (CreateOrganization request, IOrganizationAccess access, CancellationToken token) =>
                    request.IsDemo
                        ? access.CreateDemoAsync(request.Name, token)
                        : access.CreateAsync(request.Name, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(422)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("CreateOrganization");

        var organization = api.MapGroup("/organizations/{organizationSlug}")
            .RequireTenant()
            .WithTags("Organizations")
            .AddEndpointFilter<CanonicalOrganizationAddress>();
        organization
            .MapGet(
                "",
                (string organizationSlug, IOrganizationAccess access, CancellationToken token) =>
                    access.GetAsync(token)
            )
            .WithName("GetOrganization")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPut(
                "",
                (
                    string organizationSlug,
                    RenameOrganization request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) => access.RenameAsync(request.Name, request.ExpectedVersion, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("RenameOrganization")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapPut(
                "/slug",
                (
                    string organizationSlug,
                    ChangeOrganizationSlug request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) => access.ChangeSlugAsync(request.Slug, request.ExpectedVersion, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .WithName("ChangeOrganizationSlug")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        organization
            .MapGet(
                "/history",
                (string organizationSlug, IOrganizationAccess access, CancellationToken token) =>
                    access.GetHistoryAsync(token)
            )
            .WithName("GetOrganizationHistory")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        OrganizationWorkingCalendarEndpoints.Map(organization);
        OrganizationStructureEndpoints.Map(organization);
        OrganizationOperationsEndpoints.Map(organization);
        OrganizationInferenceAllowanceEndpoints.Map(organization);

        return organization;
    }

    private sealed record CreateOrganization(string Name, bool IsDemo = false);

    private sealed record RenameOrganization(string Name, long ExpectedVersion);

    private sealed record ChangeOrganizationSlug(string Slug, long ExpectedVersion);
}
