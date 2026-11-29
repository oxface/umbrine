using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Umbrine.Workforce;

internal static class StaffAuthentication
{
    internal const string Oidc = "workforce";
    internal const string Read = "operations.read";
    internal const string Manage = "operations.allowances.manage";
    internal const string ManageAvailability = "operations.organization-availability.manage";
    internal const string ManageCapabilities = "operations.capabilities.manage";
    internal const string ManageSupport = "operations.support.manage";
    internal const string CapabilitiesRole = "umbrine.capabilities.manage";
    internal const string SupportRole = "umbrine.support.manage";
    internal const string AvailabilityRole = "umbrine.organizations.manage-availability";

    internal static void Configure(WebApplicationBuilder builder, bool generatingOpenApi)
    {
        var sessionLifetime =
            builder.Configuration.GetValue<TimeSpan?>("Authentication:SessionLifetime")
            ?? TimeSpan.FromHours(8);
        if (sessionLifetime <= TimeSpan.Zero)
            throw new InvalidOperationException(
                "Authentication:SessionLifetime must be a positive duration."
            );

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
                options.ExpireTimeSpan = sessionLifetime;
                options.SlidingExpiration = false;
                options.Events.OnValidatePrincipal = context =>
                {
                    var now = (context.Options.TimeProvider ?? TimeProvider.System).GetUtcNow();
                    if (
                        context.Properties.IssuedUtc is not { } issuedAt
                        || now - issuedAt >= context.Options.ExpireTimeSpan
                    )
                        context.RejectPrincipal();

                    return Task.CompletedTask;
                };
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
            options.AddPolicy(
                ManageAvailability,
                policy =>
                    policy
                        .RequireAuthenticatedUser()
                        .RequireAssertion(context =>
                            IsStaff(context.User, authority)
                            && context.User.HasClaim("roles", AvailabilityRole)
                        )
            );
            options.AddPolicy(
                ManageCapabilities,
                policy =>
                    policy
                        .RequireAuthenticatedUser()
                        .RequireAssertion(context =>
                            IsStaff(context.User, authority)
                            && context.User.HasClaim("roles", CapabilitiesRole)
                        )
            );
            options.AddPolicy(
                ManageSupport,
                policy =>
                    policy
                        .RequireAuthenticatedUser()
                        .RequireAssertion(context =>
                            IsStaff(context.User, authority)
                            && context.User.HasClaim("roles", SupportRole)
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
