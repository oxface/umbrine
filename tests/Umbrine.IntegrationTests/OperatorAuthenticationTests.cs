using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Azure.Core;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Umbrine.Access.Contracts;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OperatorAuthenticationTests(FoundationFixture fixture)
{
    private const string WorkforceTenant = "adb159b5-e58b-4eac-acc7-fa187ddca56e";
    private const string WorkforceApp = "9e340a18-1897-4639-80ac-36fd263c40fd";
    private const string EnterpriseApp = "9921a963-1cd6-4cee-a23d-edbca853ffed";
    private const string WorkforceUser = "10b33674-acda-46fa-9fe8-18f0423ec093";
    private const string StaffGrant = "e9615a67-4011-4b5f-a44f-85d8f5673cb6";
    private const string AllowanceGrant = "223b3510-29dc-4a02-b747-ad21126755ea";
    private const string AvailabilityGrant = "f47a751d-05d4-4962-92e6-f59a10a1caf0";
    private const string EntraAuthority =
        "https://login.microsoftonline.com/" + WorkforceTenant + "/v2.0";

    [Fact]
    public async Task WorkforceCookie_DirectoryRolesChange_ExistingSessionLosesOnlyRemovedAuthority()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new StaffSessionClock(DateTimeOffset.UtcNow);
        var graph = new WorkforceGraph();
        var owner = await fixture.Account($"revocation-owner-{Guid.NewGuid():N}");
        await using var customer = fixture.Services(owner.Id, null);
        var organization = await customer
            .GetRequiredService<IOrganizationAccess>()
            .CreateAsync("Workforce revocation test", cancellationToken);
        var organizationPath = $"/api/operations/organizations/{organization.Slug}";
        var allowancePath = $"{organizationPath}/allowance";
        await using var application = new OperatorApplication(fixture.OperatorConnectionString);
        await using var cookies = UseWorkforceDirectory(application, clock, graph);
        using var client = cookies.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }
        );
        using var signIn = await client.PostAsync(
            "/testing/staff-sign-in",
            null,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);
        var initial = await client.GetFromJsonAsync<WorkforceSession>(
            "/api/session",
            cancellationToken
        );
        Assert.True(initial!.CanManageAllowances);
        Assert.True(initial.CanManageOrganizationAvailability);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", initial.CsrfToken);
        using var granted = await client.PutAsJsonAsync(
            allowancePath,
            new ChangeAllowance(1, 100, 0, "Initial grant"),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.OK, granted.StatusCode);

        graph.RoleIds = [StaffGrant, AvailabilityGrant];
        graph.IncludeUnrelatedAllowanceGrant = true;
        clock.Advance(TimeSpan.FromMinutes(4));
        var cached = await client.GetFromJsonAsync<WorkforceSession>(
            "/api/session",
            cancellationToken
        );
        Assert.True(cached!.CanManageAllowances);

        clock.Advance(TimeSpan.FromMinutes(1));
        var refreshed = await client.GetFromJsonAsync<WorkforceSession>(
            "/api/session",
            cancellationToken
        );
        Assert.False(refreshed!.CanManageAllowances);
        Assert.True(refreshed.CanManageOrganizationAvailability);
        var allowanceChange = new ChangeAllowance(2, 200, 1, "Allowance after refresh");
        using var denied = await client.PutAsJsonAsync(
            allowancePath,
            allowanceChange,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var availability = await client.PutAsJsonAsync(
            $"{organizationPath}/availability",
            new ChangeOrganizationAvailability(false, 0, "Availability grant retained"),
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.OK, availability.StatusCode);

        graph.Unavailable = true;
        clock.Advance(TimeSpan.FromMinutes(5));
        using var unavailable = await client.GetAsync("/api/session", cancellationToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
        using var unavailableWrite = await client.PutAsJsonAsync(
            allowancePath,
            allowanceChange,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailableWrite.StatusCode);

        graph.Unavailable = false;
        graph.RoleIds = [AvailabilityGrant];
        clock.Advance(TimeSpan.FromMinutes(5));
        using var revoked = await client.GetAsync("/api/session", cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, WorkforceTenant)]
    [InlineData(HttpStatusCode.NotFound, WorkforceTenant)]
    [InlineData(HttpStatusCode.OK, EnterpriseApp)]
    public async Task WorkforceCookie_DisabledMissingOrWrongTenant_RejectsSession(
        HttpStatusCode directoryStatus,
        string tenant
    )
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new StaffSessionClock(DateTimeOffset.UtcNow);
        var graph = new WorkforceGraph { AccountStatus = directoryStatus, AccountEnabled = false };
        await using var application = new OperatorApplication(fixture.OperatorConnectionString);
        await using var cookies = UseWorkforceDirectory(application, clock, graph, tenant);
        using var client = cookies.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }
        );
        using var signIn = await client.PostAsync(
            "/testing/staff-sign-in",
            null,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);

        using var denied = await client.GetAsync("/api/session", cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal(tenant == WorkforceTenant ? 2 : 0, graph.RequestCount);
    }

    [Theory]
    [InlineData("Staging")]
    [InlineData("Development")]
    [InlineData("Testing")]
    public async Task WorkforceDirectory_EntraWithoutTenant_RejectsStartup(string environment)
    {
        await using var application = new OperatorApplication(fixture.OperatorConnectionString);
        await using var invalid = application.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Oidc:Authority", EntraAuthority);
            builder.UseSetting("Oidc:ClientId", WorkforceApp);
        });
        var error = Assert.Throws<InvalidOperationException>(() =>
        {
            using var client = invalid.CreateClient();
        });
        Assert.Contains("WorkforceDirectory:TenantId", error.Message);
    }

    [Theory]
    [InlineData(null, "/")]
    [InlineData("/organizations/demo?tab=~/history", "/organizations/demo?tab=~/history")]
    [InlineData("~/organizations/demo", "/organizations/demo")]
    [InlineData("https://example.invalid/organizations/demo", "/")]
    public async Task WorkforceLogin_ReturnDestination_UsesLocalPathOrRoot(
        string? returnUrl,
        string expected
    )
    {
        const string issuer = "https://workforce.test";
        string? returnDestination = null;
        await using var application = new OperatorApplication(fixture.OperatorConnectionString);
        await using var login = application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.Configure<OpenIdConnectOptions>(
                    "workforce",
                    options =>
                    {
                        options.Configuration = new OpenIdConnectConfiguration
                        {
                            Issuer = issuer,
                            AuthorizationEndpoint = issuer + "/authorize",
                        };
                        options.Events.OnRedirectToIdentityProvider = context =>
                        {
                            returnDestination = context.Properties.RedirectUri;
                            context.Response.StatusCode = StatusCodes.Status204NoContent;
                            context.HandleResponse();
                            return Task.CompletedTask;
                        };
                    }
                )
            )
        );
        using var client = login.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }
        );
        var query = returnUrl is null
            ? QueryString.Empty
            : QueryString.Create("returnUrl", returnUrl);
        using var response = await client.GetAsync(
            "/auth/login" + query,
            TestContext.Current.CancellationToken
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(expected, returnDestination);
    }

    [Theory]
    [InlineData(null, 8, false)]
    [InlineData(null, 8, true)]
    [InlineData("12:00:00", 12, false)]
    [InlineData("12:00:00", 12, true)]
    public async Task WorkforceCookie_ConfiguredLifetime_ExpiresDespiteActivity(
        string? configuredLifetime,
        int lifetimeHours,
        bool extendedTicketLifetime
    )
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new StaffSessionClock(DateTimeOffset.UtcNow);
        await using var application = new OperatorApplication(fixture.OperatorConnectionString);
        await using var cookies = application.WithWebHostBuilder(builder =>
        {
            if (configuredLifetime is not null)
                builder.UseSetting("Authentication:SessionLifetime", configuredLifetime);

            builder.ConfigureServices(services =>
            {
                services.Configure<AuthenticationOptions>(options =>
                    options.DefaultAuthenticateScheme =
                        CookieAuthenticationDefaults.AuthenticationScheme
                );
                services.Configure<CookieAuthenticationOptions>(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    options => options.TimeProvider = clock
                );
                services.AddTransient<IStartupFilter>(_ => new StaffCookieSignIn(
                    clock,
                    extendedTicketLifetime
                ));
            });
        });
        using var client = cookies.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }
        );
        using (
            var signIn = await client.PostAsync("/testing/staff-sign-in", null, cancellationToken)
        )
            Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);

        async Task AssertAdmittedAsync()
        {
            using var response = await client.GetAsync(
                "/api/operations/installation",
                cancellationToken
            );
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.DoesNotContain(
                response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [],
                value => value.StartsWith("__Host-umbral=", StringComparison.Ordinal)
            );
        }

        await AssertAdmittedAsync();
        clock.Advance(TimeSpan.FromMinutes(31));
        await AssertAdmittedAsync();
        clock.Advance(TimeSpan.FromHours(lifetimeHours) - TimeSpan.FromMinutes(32));
        await AssertAdmittedAsync();
        clock.Advance(TimeSpan.FromMinutes(2));
        using var expired = await client.GetAsync(
            "/api/operations/installation",
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-01:00:00")]
    [InlineData("not-a-duration")]
    public async Task WorkforceCookie_InvalidConfiguredLifetime_RejectsStartup(string lifetime)
    {
        await using var application = new OperatorApplication(fixture.OperatorConnectionString);
        await using var invalid = application.WithWebHostBuilder(builder =>
            builder.UseSetting("Authentication:SessionLifetime", lifetime)
        );
        var error = Assert.Throws<InvalidOperationException>(() =>
        {
            using var client = invalid.CreateClient();
        });
        Assert.Contains("Authentication:SessionLifetime", error.Message);
    }

    private sealed class StaffSessionClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => now.UtcTicks;

        internal void Advance(TimeSpan elapsed) => now += elapsed;
    }

    private sealed record WorkforceSession(
        bool CanManageAllowances,
        bool CanManageOrganizationAvailability,
        string CsrfToken
    );

    private static WebApplicationFactory<Umbrine.Workforce.OperatorProgram> UseWorkforceDirectory(
        OperatorApplication application,
        StaffSessionClock clock,
        WorkforceGraph graph,
        string tenant = WorkforceTenant
    ) =>
        application.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Oidc:Authority", EntraAuthority);
            builder.UseSetting("Oidc:ClientId", WorkforceApp);
            builder.UseSetting("WorkforceDirectory:TenantId", WorkforceTenant);
            builder.UseSetting("WorkforceDirectory:ServicePrincipalId", EnterpriseApp);
            builder.ConfigureServices(services =>
            {
                services.Configure<AuthenticationOptions>(options =>
                    options.DefaultAuthenticateScheme =
                        CookieAuthenticationDefaults.AuthenticationScheme
                );
                services.Configure<CookieAuthenticationOptions>(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    options => options.TimeProvider = clock
                );
                services.AddSingleton<TokenCredential, WorkforceGraphCredential>();
                services
                    .AddHttpClient("workforce-directory")
                    .ConfigurePrimaryHttpMessageHandler(() => graph);
                services.AddTransient<IStartupFilter>(_ => new StaffCookieSignIn(
                    clock,
                    false,
                    tenant
                ));
            });
        });

    private sealed class WorkforceGraphCredential : TokenCredential
    {
        public override AccessToken GetToken(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken
        ) => new("synthetic-graph-token", DateTimeOffset.UtcNow.AddMinutes(10));

        public override ValueTask<AccessToken> GetTokenAsync(
            TokenRequestContext requestContext,
            CancellationToken cancellationToken
        ) => ValueTask.FromResult(GetToken(requestContext, cancellationToken));
    }

    private sealed class WorkforceGraph : HttpMessageHandler
    {
        internal string[] RoleIds { get; set; } = [StaffGrant, AllowanceGrant, AvailabilityGrant];
        internal bool IncludeUnrelatedAllowanceGrant { get; set; }
        internal bool Unavailable { get; set; }
        internal HttpStatusCode AccountStatus { get; init; } = HttpStatusCode.OK;
        internal bool AccountEnabled { get; init; } = true;
        internal int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Assert.Equal("graph.microsoft.com", request.RequestUri!.Host);
            Assert.Equal("synthetic-graph-token", request.Headers.Authorization?.Parameter);
            RequestCount++;
            if (Unavailable)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

            if (
                request.RequestUri.AbsolutePath == $"/v1.0/users/{WorkforceUser}"
                && AccountStatus != HttpStatusCode.OK
            )
                return Task.FromResult(new HttpResponseMessage(AccountStatus));

            object body = request.RequestUri.AbsolutePath switch
            {
                $"/v1.0/servicePrincipals/{EnterpriseApp}" => new
                {
                    id = EnterpriseApp,
                    appId = WorkforceApp,
                    appRoles = new[]
                    {
                        new
                        {
                            id = StaffGrant,
                            value = "umbrine.operations",
                            isEnabled = true,
                        },
                        new
                        {
                            id = AllowanceGrant,
                            value = "umbrine.allowances.manage",
                            isEnabled = true,
                        },
                        new
                        {
                            id = AvailabilityGrant,
                            value = "umbrine.organizations.manage-availability",
                            isEnabled = true,
                        },
                    },
                },
                $"/v1.0/users/{WorkforceUser}" => new { accountEnabled = AccountEnabled },
                $"/v1.0/users/{WorkforceUser}/appRoleAssignments" => new
                {
                    value = RoleIds
                        .Select(id => new { appRoleId = id, resourceId = EnterpriseApp })
                        .Concat(
                            IncludeUnrelatedAllowanceGrant
                                ? [new { appRoleId = AllowanceGrant, resourceId = WorkforceApp }]
                                : []
                        ),
                },
                _ => throw new InvalidOperationException("Unexpected Graph request."),
            };
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) }
            );
        }
    }

    private sealed class StaffCookieSignIn(
        TimeProvider clock,
        bool extendedTicketLifetime,
        string? entraTenant = null
    ) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.Use(
                    async (context, nextRequest) =>
                    {
                        if (context.Request.Path != "/testing/staff-sign-in")
                        {
                            await nextRequest();
                            return;
                        }

                        var identity = new ClaimsIdentity(
                            [
                                new Claim(
                                    "iss",
                                    entraTenant is null ? "https://workforce.test" : EntraAuthority
                                ),
                                new Claim("sub", "operator-session-test"),
                                new Claim("name", "Session test operator"),
                                new Claim("roles", "umbrine.operations"),
                            ],
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            "name",
                            "roles"
                        );
                        if (entraTenant is not null)
                        {
                            identity.AddClaim(new Claim("tid", entraTenant));
                            identity.AddClaim(new Claim("oid", WorkforceUser));
                            identity.AddClaim(new Claim("roles", "umbrine.allowances.manage"));
                            identity.AddClaim(
                                new Claim("roles", "umbrine.organizations.manage-availability")
                            );
                        }

                        await context.SignInAsync(
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            new ClaimsPrincipal(identity),
                            new AuthenticationProperties
                            {
                                ExpiresUtc = extendedTicketLifetime
                                    ? clock.GetUtcNow().AddDays(14)
                                    : null,
                            }
                        );
                        context.Response.StatusCode = StatusCodes.Status204NoContent;
                    }
                );
                next(app);
            };
    }
}
