using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Umbrine.Workforce;

internal static class StaffAuthentication
{
    internal const string Oidc = "workforce";
    internal const string Read = "operations.read";
    internal const string Manage = "operations.allowances.manage";

    internal static void Configure(WebApplicationBuilder builder, bool generatingOpenApi)
    {
        var authority =
            builder.Configuration["Oidc:Authority"]
            ?? (
                generatingOpenApi
                    ? "https://openapi.invalid"
                    : throw new InvalidOperationException("Configure the workforce Oidc:Authority.")
            );
        builder
            .Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "__Host-umbral";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            })
            .AddOpenIdConnect(
                Oidc,
                options =>
                {
                    options.Authority = authority;
                    options.ClientId =
                        builder.Configuration["Oidc:ClientId"]
                        ?? throw new InvalidOperationException(
                            "Configure workforce Oidc:ClientId."
                        );
                    options.ClientSecret = builder.Configuration["Oidc:ClientSecret"];
                    options.ResponseType = "code";
                    options.MapInboundClaims = false;
                    options.ClaimActions.Remove("iss");
                    options.TokenValidationParameters.NameClaimType = "name";
                    options.TokenValidationParameters.RoleClaimType = "roles";
                    options.UsePkce = true;
                    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
                    options.Events.OnTokenValidated = context =>
                    {
                        if (
                            (
                                context.TokenEndpointResponse?.IdToken
                                ?? context.ProtocolMessage.IdToken
                            ) is
                            { Length: > 0 } id
                        )
                            context.Properties!.StoreTokens([
                                new AuthenticationToken { Name = "id_token", Value = id },
                            ]);
                        return Task.CompletedTask;
                    };
                }
            );
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(
                Read,
                policy =>
                    policy
                        .RequireAuthenticatedUser()
                        .RequireAssertion(context => IsStaff(context.User, authority))
            );
            options.AddPolicy(
                Manage,
                policy =>
                    policy
                        .RequireAuthenticatedUser()
                        .RequireAssertion(context =>
                            IsStaff(context.User, authority)
                            && context.User.HasClaim("roles", "umbrine.allowances.manage")
                        )
            );
        });
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "__Host-umbral-csrf";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.HttpOnly = true;
        });
    }

    private static bool IsStaff(ClaimsPrincipal user, string authority) =>
        user.FindAll("iss").Select(x => x.Value).SequenceEqual([authority])
        && user.FindAll("sub").Count() == 1
        && !string.IsNullOrWhiteSpace(user.FindFirstValue("sub"))
        && user.HasClaim("roles", "umbrine.operations");
}
