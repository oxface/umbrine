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
    internal const string StaffRole = "umbrine.operations";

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
        var directory = WorkforceDirectory.Configure(builder, authority, generatingOpenApi);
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
                    ValidateStaffCookieAsync(context, authority, directory);
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode =
                        context.HttpContext.Features.Get<WorkforceDirectoryUnavailable>() is null
                            ? StatusCodes.Status401Unauthorized
                            : StatusCodes.Status503ServiceUnavailable;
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
                    if (directory is not null)
                        options.Scope.Add("profile");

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

    private static async Task ValidateStaffCookieAsync(
        CookieValidatePrincipalContext context,
        string authority,
        WorkforceDirectorySettings? directory
    )
    {
        var clock = context.Options.TimeProvider ?? TimeProvider.System;
        var now = clock.GetUtcNow();
        if (
            context.Properties.IssuedUtc is not { } issuedAt
            || now - issuedAt >= context.Options.ExpireTimeSpan
        )
        {
            context.RejectPrincipal();
            return;
        }

        if (directory is null)
            return;

        if (
            context.Principal is not { } principal
            || !IsStaff(principal, authority)
            || principal.Identities.Take(2).ToArray() is not [{ IsAuthenticated: true } identity]
            || ReadDirectoryId(identity, "tid") != directory.TenantId
            || ReadDirectoryId(identity, "oid") is not { } objectId
        )
        {
            context.RejectPrincipal();
            return;
        }

        var roles = await context
            .HttpContext.RequestServices.GetRequiredService<WorkforceDirectory>()
            .GetCurrentRolesAsync(objectId, clock, context.HttpContext.RequestAborted);
        if (roles is null || !roles.Contains(StaffRole))
        {
            if (roles is null)
                context.HttpContext.Features.Set(new WorkforceDirectoryUnavailable());

            context.RejectPrincipal();
            return;
        }

        var currentIdentity = new ClaimsIdentity(identity);
        foreach (
            var claim in currentIdentity
                .FindAll("roles")
                .Where(claim => !roles.Contains(claim.Value))
                .ToArray()
        )
            currentIdentity.RemoveClaim(claim);

        // Strip stale grants for this request without renewing the original ticket or adding new grants.
        context.ReplacePrincipal(new ClaimsPrincipal(currentIdentity));
    }

    private sealed class WorkforceDirectoryUnavailable;

    private static Guid? ReadDirectoryId(ClaimsIdentity identity, string type) =>
        identity.FindAll(type).Take(2).ToArray() is [var claim]
        && Guid.TryParseExact(claim.Value, "D", out var id)
        && id != Guid.Empty
            ? id
            : null;

    private static bool IsStaff(ClaimsPrincipal user, string authority) =>
        user.FindAll("iss").Select(x => x.Value).SequenceEqual([authority])
        && user.FindAll("sub").Count() == 1
        && !string.IsNullOrWhiteSpace(user.FindFirstValue("sub"))
        && user.HasClaim("roles", StaffRole);
}
