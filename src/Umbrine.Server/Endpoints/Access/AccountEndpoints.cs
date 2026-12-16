using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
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

        // An expired ticket must not challenge: that would start a new sign-in at the provider.
        // Signing out is then only clearing the stale cookie the request carried and removing its
        // stored session, if any. A request with no auth cookie changes nothing: the Lax cookie is
        // absent from cross-site POSTs, and a clearing response would end the user's live session
        // without the CSRF token.
        app.MapPost(
                "/auth/logout",
                async (
                    HttpContext context,
                    IAntiforgery antiforgery,
                    IOptionsMonitor<CookieAuthenticationOptions> cookieOptions
                ) =>
                {
                    if (context.User.Identity?.IsAuthenticated != true)
                    {
                        var cookieName = cookieOptions
                            .Get(CookieAuthenticationDefaults.AuthenticationScheme)
                            .Cookie.Name!;

                        return context.Request.Cookies.ContainsKey(cookieName)
                            ? Results.SignOut(
                                new AuthenticationProperties { RedirectUri = "/" },
                                [CookieAuthenticationDefaults.AuthenticationScheme]
                            )
                            : Results.LocalRedirect("/");
                    }

                    await antiforgery.ValidateRequestAsync(context);

                    return Results.SignOut(
                        new AuthenticationProperties { RedirectUri = "/" },
                        [CookieAuthenticationDefaults.AuthenticationScheme, Authentication.Oidc]
                    );
                }
            )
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
