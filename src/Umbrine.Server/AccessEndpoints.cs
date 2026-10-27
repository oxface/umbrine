using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Umbrine.Access.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server;

internal static class AccessEndpoints
{
    internal static void MapAccessEndpoints(this WebApplication app)
    {
        app.MapGet(
                "/auth/login",
                (string? returnUrl) =>
                    Results.Challenge(
                        new AuthenticationProperties
                        {
                            RedirectUri = RedirectHttpResult.IsLocalUrl(returnUrl)
                                ? NormalizeLocalPath(returnUrl!)
                                : "/",
                        },
                        [Authentication.Oidc]
                    )
            )
            .AllowAnonymous()
            .AllowTenantless()
            .ExcludeFromDescription();

        app.MapPost(
                "/auth/logout",
                () =>
                    Results.SignOut(
                        new AuthenticationProperties { RedirectUri = "/" },
                        [CookieAuthenticationDefaults.AuthenticationScheme, Authentication.Oidc]
                    )
            )
            .RequireAuthorization()
            .AllowTenantless()
            .AddEndpointFilter<ValidateAntiforgery>()
            .ExcludeFromDescription();

        var api = app.MapGroup("/api")
            .RequireAuthorization()
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(500);
        api.MapGet(
                "/session",
                (HttpContext context, IAntiforgery antiforgery, CurrentAccount account) =>
                {
                    return TypedResults.Ok(
                        new SessionResponse(
                            account.RequireUser(),
                            antiforgery.GetAndStoreTokens(context).RequestToken!
                        )
                    );
                }
            )
            .AllowTenantless()
            .WithName("GetSession")
            .WithTags("Account");

        var global = api.MapGroup("/organizations").AllowTenantless().WithTags("Organizations");
        global
            .MapGet(
                "",
                (IOrganizationAccess access, CancellationToken token) => access.ListAsync(token)
            )
            .WithName("ListOrganizations");
        global
            .MapPost(
                "",
                (CreateOrganization request, IOrganizationAccess access, CancellationToken token) =>
                    access.CreateAsync(request.Name, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(422)
            .WithName("CreateOrganization");

        var organization = api.MapGroup("/organizations/{organizationId:guid}")
            .RequireTenant()
            .WithTags("Organizations");
        organization
            .MapGet(
                "",
                (Guid organizationId, IOrganizationAccess access, CancellationToken token) =>
                    access.GetAsync(token)
            )
            .WithName("GetOrganization");
        organization
            .MapPut(
                "",
                (
                    Guid organizationId,
                    RenameOrganization request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) => access.RenameAsync(request.Name, request.ExpectedVersion, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("RenameOrganization");
        organization
            .MapGet(
                "/members",
                (Guid organizationId, IOrganizationAccess access, CancellationToken token) =>
                    access.ListMembersAsync(token)
            )
            .WithName("ListMemberships");
        organization
            .MapPost(
                "/members/{userId:guid}/suspend",
                async (
                    Guid organizationId,
                    Guid userId,
                    SuspendMembership request,
                    IOrganizationAccess access,
                    CancellationToken token
                ) =>
                {
                    await access.SuspendMembershipAsync(userId, request.ExpectedVersion, token);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .WithName("SuspendMembership");
        organization
            .MapGet(
                "/history",
                (Guid organizationId, IOrganizationAccess access, CancellationToken token) =>
                    access.GetHistoryAsync(token)
            )
            .WithName("GetOrganizationHistory");
    }

    private static string NormalizeLocalPath(string path) =>
        path.StartsWith("~/", StringComparison.Ordinal) ? path[1..] : path;

    internal sealed record SessionResponse(ApplicationUser User, string CsrfToken);

    private sealed record CreateOrganization(string Name);

    private sealed record RenameOrganization(string Name, long ExpectedVersion);

    private sealed record SuspendMembership(long ExpectedVersion);
}
