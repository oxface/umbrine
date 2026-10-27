using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Umbrine.Access.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class AccountEndpoints
{
    internal static void Map(WebApplication app, RouteGroupBuilder api)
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

        api.MapGet(
                "/session",
                (HttpContext context, IAntiforgery antiforgery, CurrentAccount account) =>
                {
                    return TypedResults.Ok(
                        new SessionResponse(
                            account.RequireUser(),
                            account.VerifiedEmail,
                            antiforgery.GetAndStoreTokens(context).RequestToken!
                        )
                    );
                }
            )
            .AllowTenantless()
            .WithName("GetSession")
            .WithTags("Account");
    }

    private static string NormalizeLocalPath(string path) =>
        path.StartsWith("~/", StringComparison.Ordinal) ? path[1..] : path;

    internal sealed record SessionResponse(
        ApplicationUser User,
        string? VerifiedEmail,
        string CsrfToken
    );
}
