using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class CustomerAuthenticationTests(FoundationFixture fixture)
{
    [Theory]
    [InlineData(null, 12, false)]
    [InlineData("04:00:00", 4, false)]
    [InlineData(null, 12, true)]
    [InlineData("04:00:00", 4, true)]
    public async Task CustomerCookie_ActiveSession_ReachesAbsoluteExpiry(
        string? configuredLifetime,
        int hours,
        bool extendedTicketLifetime
    )
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var application = fixture.Application.WithWebHostBuilder(builder =>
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
                services.AddTransient<IStartupFilter>(_ => new CustomerCookieSignIn(
                    clock,
                    extendedTicketLifetime
                ));
            });
        });
        using var client = application.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }
        );
        using var signIn = await client.PostAsync(
            "/testing/customer-sign-in",
            null,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);

        var lifetime = TimeSpan.FromHours(hours);
        clock.Advance(lifetime - TimeSpan.FromMinutes(1));
        using var active = await client.GetAsync("/api/session", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, active.StatusCode);

        clock.Advance(TimeSpan.FromMinutes(1));
        using var expired = await client.GetAsync("/api/session", cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
        Assert.DoesNotContain(
            active.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            cookie => cookie.StartsWith("__Host-umbrine=", StringComparison.Ordinal)
        );
    }

    private sealed class SessionClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        internal void Advance(TimeSpan elapsed) => now += elapsed;
    }

    [Fact]
    public async Task CustomerLogout_ExpiredTicket_ClearsCookieWithoutStartingSignIn()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var application = ClockedApplication(clock);
        using var client = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        using var signIn = await client.PostAsync(
            "/testing/customer-sign-in",
            null,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);

        clock.Advance(TimeSpan.FromHours(12));
        using var logout = await client.PostAsync("/auth/logout", null, cancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.DoesNotContain("/auth/login", logout.Headers.Location?.ToString());
        Assert.Contains(
            logout.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            cookie =>
                cookie.StartsWith("__Host-umbrine=;", StringComparison.Ordinal)
                && cookie.Contains("expires=Thu, 01 Jan 1970", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task CustomerLogout_LiveTicketWithoutCsrfToken_KeepsSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var application = ClockedApplication(clock);
        using var client = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        using var signIn = await client.PostAsync(
            "/testing/customer-sign-in",
            null,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);

        using var logout = await client.PostAsync("/auth/logout", null, cancellationToken);
        using var session = await client.GetAsync("/api/session", cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, logout.StatusCode);
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
    }

    [Fact]
    public async Task CustomerLogout_RequestWithoutAuthCookie_ChangesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var application = ClockedApplication(clock);
        using var client = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );

        using var logout = await client.PostAsync("/auth/logout", null, cancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.DoesNotContain("/auth/login", logout.Headers.Location?.ToString());
        Assert.DoesNotContain(
            logout.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            cookie => cookie.StartsWith("__Host-umbrine=", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task CustomerLogout_LiveTicketWithCsrfToken_SignsOutAtProvider()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var application = ClockedApplication(clock);
        using var client = application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        using var signIn = await client.PostAsync(
            "/testing/customer-sign-in",
            null,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);
        var session = await client.GetFromJsonAsync<JsonElement>("/api/session", cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/logout");
        request.Headers.Add("X-CSRF-TOKEN", session.GetProperty("csrfToken").GetString());

        using var logout = await client.SendAsync(request, cancellationToken);
        using var afterLogout = await client.GetAsync("/api/session", cancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.StartsWith("https://identity.test/end-session", logout.Headers.Location?.ToString());
        Assert.Contains(
            logout.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies : [],
            cookie => cookie.StartsWith("__Host-umbrine=;", StringComparison.Ordinal)
        );
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    private WebApplicationFactory<Program> ClockedApplication(SessionClock clock) =>
        fixture.Application.WithWebHostBuilder(builder =>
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
                services.AddTransient<IStartupFilter>(_ => new CustomerCookieSignIn(clock, false));
                // A static provider configuration keeps RP-initiated sign-out off the network.
                services.Configure<OpenIdConnectOptions>("oidc", options =>
                    options.Configuration = new OpenIdConnectConfiguration
                    {
                        Issuer = "https://identity.test",
                        EndSessionEndpoint = "https://identity.test/end-session",
                    }
                );
            })
        );

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-01:00:00")]
    [InlineData("not-a-duration")]
    public async Task CustomerCookie_InvalidConfiguredLifetime_RejectsStartup(string lifetime)
    {
        await using var application = fixture.Application.WithWebHostBuilder(builder =>
            builder.UseSetting("Authentication:SessionLifetime", lifetime)
        );
        var error = Assert.Throws<InvalidOperationException>(() =>
        {
            using var client = application.CreateClient();
        });
        Assert.Contains("Authentication:SessionLifetime", error.Message);
    }

    private sealed class CustomerCookieSignIn(TimeProvider clock, bool extendedTicketLifetime)
        : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.Use(
                    async (context, nextRequest) =>
                    {
                        if (context.Request.Path != "/testing/customer-sign-in")
                        {
                            await nextRequest();
                            return;
                        }

                        var identity = new ClaimsIdentity(
                            [
                                new Claim("iss", "https://identity.test"),
                                new Claim("sub", "customer-session-test"),
                            ],
                            CookieAuthenticationDefaults.AuthenticationScheme
                        );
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
