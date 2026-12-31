using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Umbrine.IntegrationTests;

/// <summary>
/// Signs in through the real customer cookie scheme at <c>/testing/customer-sign-in</c>, standing
/// in for the OIDC callback so tests exercise the native cookie handler.
/// </summary>
internal sealed class CustomerCookieSignIn(TimeProvider clock, bool extendedTicketLifetime)
    : IStartupFilter
{
    internal const string Path = "/testing/customer-sign-in";
    internal const string Subject = "customer-session-test";

    // Production keeps the provider's ID token in the ticket for RP-initiated logout.
    internal const string IdToken = "customer-session-test-id-token";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
        app =>
        {
            app.Use(
                async (context, nextRequest) =>
                {
                    if (context.Request.Path != Path)
                    {
                        await nextRequest();
                        return;
                    }

                    var identity = new ClaimsIdentity(
                        [new Claim("iss", "https://identity.test"), new Claim("sub", Subject)],
                        CookieAuthenticationDefaults.AuthenticationScheme
                    );
                    var properties = new AuthenticationProperties
                    {
                        ExpiresUtc = extendedTicketLifetime ? clock.GetUtcNow().AddDays(14) : null,
                    };
                    properties.StoreTokens([
                        new AuthenticationToken { Name = "id_token", Value = IdToken },
                    ]);
                    await context.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(identity),
                        properties
                    );
                    context.Response.StatusCode = StatusCodes.Status204NoContent;
                }
            );
            next(app);
        };

    internal static string? ReadCookie(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies
                .Where(cookie => cookie.StartsWith($"{name}=", StringComparison.Ordinal))
                .Select(cookie => cookie[(name.Length + 1)..].Split(';')[0])
                .LastOrDefault()
            : null;
}
