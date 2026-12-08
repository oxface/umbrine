using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Umbrine.Access.Contracts;

namespace Umbrine.Server.Endpoints.Access;

internal static class AccountEndpoints
{
    internal static void Map(WebApplication app, RouteGroupBuilder api)
    {
        app.MapGet("/auth/login", (string? returnUrl) =>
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

        // An expired or missing ticket must not challenge: that would start a new sign-in at the
        // provider. Signing out is then only clearing the stale cookie. A live ticket keeps CSRF.
        app.MapPost("/auth/logout", async (HttpContext context, IAntiforgery antiforgery) =>
            {
                if (context.User.Identity?.IsAuthenticated != true)
                    return Results.SignOut(
                        new AuthenticationProperties { RedirectUri = "/" },
                        [CookieAuthenticationDefaults.AuthenticationScheme]
                    );

                await antiforgery.ValidateRequestAsync(context);

                return Results.SignOut(
                    new AuthenticationProperties { RedirectUri = "/" },
                    [CookieAuthenticationDefaults.AuthenticationScheme, Authentication.Oidc]
                );
            })
            .AllowAnonymous()
            .AllowTenantless()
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
