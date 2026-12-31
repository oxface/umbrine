using Gloaming.ActorIdentity.AspNetCore;
using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Umbrine.Access.Contracts;
using Umbrine.Hosting;

namespace Umbrine.Server;

internal static class Authentication
{
    internal const string Oidc = "oidc";

    internal static void AddIdentity(WebApplicationBuilder builder, bool generatingOpenApi)
    {
        var configuration = builder.Configuration;
        var sessionLifetime = configuration.GetValue<TimeSpan?>("Authentication:SessionLifetime")
            ?? TimeSpan.FromHours(12);
        if (sessionLifetime <= TimeSpan.Zero)
            throw new InvalidOperationException(
                "Authentication:SessionLifetime must be a positive duration."
            );

        var trustLocalEmail = configuration.GetValue<bool>("Oidc:TrustLocalEmail");
        if (trustLocalEmail && !builder.Environment.IsDevelopment())
            throw new InvalidOperationException(
                "Oidc:TrustLocalEmail is allowed only in Development."
            );
        builder.Services.AddSingleton(
            new InvitationRecipientPolicy(trustLocalEmail, configuration["Oidc:Authority"])
        );
        builder
            .Services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                options.Cookie.Name = "__Host-umbrine";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.LoginPath = "/auth/login";
                options.ExpireTimeSpan = sessionLifetime;
                options.SlidingExpiration = false;
                // Enforce the cap on tickets issued before a shorter lifetime was configured too.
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
                    if (context.Request.Path.StartsWithSegments("/api"))
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    else
                        context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            })
            .AddOpenIdConnect(Oidc, options =>
            {
                options.Authority = configuration["Oidc:Authority"]
                    ?? throw new InvalidOperationException("Configure Oidc:Authority.");
                options.ClientId = configuration["Oidc:ClientId"]
                    ?? throw new InvalidOperationException("Configure Oidc:ClientId.");
                options.ClientSecret = configuration["Oidc:ClientSecret"];
                options.ResponseType = "code";
                options.Scope.Add("email");
                options.UsePkce = true;
                options.SaveTokens = false;
                // Retain only the ID token in the encrypted server cookie for native RP-initiated logout.
                // Access and refresh tokens are neither stored nor exposed to the browser application.
                options.Events.OnTokenValidated = context =>
                {
                    if (
                        (
                            context.TokenEndpointResponse?.IdToken
                            ?? context.ProtocolMessage.IdToken
                        ) is
                        { Length: > 0 } idToken
                    )
                        context.Properties!.StoreTokens([
                            new AuthenticationToken { Name = "id_token", Value = idToken },
                        ]);
                    return Task.CompletedTask;
                };
                options.Events.OnTicketReceived = async context =>
                {
                    var services = context.HttpContext.RequestServices;
                    var policy = services.GetRequiredService<InvitationRecipientPolicy>();
                    var identity = context.Principal is { } principal
                        ? ApplicationActorResolver.ReadIdentity(principal, policy)
                        : null;
                    if (identity is null)
                        return;

                    var cancellationToken = context.HttpContext.RequestAborted;
                    var user = await services
                        .GetRequiredService<IAccountDirectory>()
                        .FindOrRegisterAsync(identity.Identity, identity.Name, cancellationToken);
                    await services
                        .GetRequiredService<INotificationAudience>()
                        .RecordVerifiedEmailAsync(
                            user.Id,
                            identity.VerifiedEmail,
                            cancellationToken
                        );
                };
                options.MapInboundClaims = false;
                options.ClaimActions.Remove("iss");
                options.TokenValidationParameters.NameClaimType = "name";
                options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            });
        builder.Services.AddAuthorization();
        // Customer tickets live server-side so logout revokes every copy of the cookie (ADR 0014).
        builder
            .Services.AddOptions<CookieAuthenticationOptions>(
                CookieAuthenticationDefaults.AuthenticationScheme
            )
            .Configure<ICustomerSessions, IDataProtectionProvider, InvitationRecipientPolicy>(
                (options, sessions, protection, policy) =>
                    options.SessionStore = new CustomerSessionStore(
                        sessions,
                        protection,
                        policy,
                        options
                    )
            );
        builder.Services.AddScoped<CurrentAccount>();
        builder.Services.AddScoped<IInvitationRecipient>(services =>
            services.GetRequiredService<CurrentAccount>()
        );
        builder.Services.AddHttpActorContext<ApplicationActorResolver>();
        builder.Services.AddRouteTenancy<OrganizationTenantResolver>("organizationSlug");
        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "__Host-umbrine-csrf";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
        CustomerDataProtection.Configure(builder, generatingOpenApi);
    }
}
