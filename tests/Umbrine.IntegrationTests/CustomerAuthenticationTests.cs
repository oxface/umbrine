using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Npgsql;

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

    private WebApplicationFactory<Program> ClockedApplication(
        SessionClock clock,
        string? sessionLifetime = null
    ) =>
        fixture.Application.WithWebHostBuilder(builder =>
        {
            if (sessionLifetime is not null)
                builder.UseSetting("Authentication:SessionLifetime", sessionLifetime);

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
            });
        });

    [Fact]
    public async Task CustomerLogout_RetainedCookieCopy_IsRejected()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var application = ClockedApplication(clock);
        using var client = BrowserClient(application);
        var retained = await SignInAsync(client, cancellationToken);
        using var beforeLogout = await SendWithCookieAsync(
            application,
            retained,
            cancellationToken
        );

        using var logout = await LogoutAsync(client, cancellationToken);
        using var afterLogout = await SendWithCookieAsync(application, retained, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, beforeLogout.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task CustomerSession_SecondServerReplica_AcceptsSessionUntilLogout()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var first = ClockedApplication(clock);
        await using var second = ClockedApplication(clock);
        using var client = BrowserClient(first);
        var cookie = await SignInAsync(client, cancellationToken);

        using var firstRequest = await SendWithCookieAsync(second, cookie, cancellationToken);
        clock.Advance(TimeSpan.FromHours(1));
        using var laterRequest = await SendWithCookieAsync(second, cookie, cancellationToken);
        using var logout = await LogoutAsync(client, cancellationToken);
        using var afterLogout = await SendWithCookieAsync(second, cookie, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, firstRequest.StatusCode);
        Assert.Equal(HttpStatusCode.OK, laterRequest.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task CustomerSession_SignIn_CookieCarriesOnlyKeyAndStoreHoldsProtectedTicket()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var account = await fixture.Account(CustomerCookieSignIn.Subject);
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var application = ClockedApplication(clock);
        using var client = BrowserClient(application);

        var cookie = await SignInAsync(client, cancellationToken);
        var carried = CookieTickets(application).Unprotect(cookie);
        Assert.NotNull(carried);
        var key = Assert.Single(carried.Principal.Claims);
        var stored = await FindStoredSessionAsync(key.Value, cancellationToken);

        Assert.Equal("Microsoft.AspNetCore.Authentication.Cookies-SessionId", key.Type);
        Assert.Null(carried.Properties.GetTokenValue("id_token"));
        Assert.NotNull(stored);
        Assert.Equal(account.Id, stored.UserId);
        Assert.Equal(clock.GetUtcNow(), stored.IssuedAt);
        Assert.Equal(clock.GetUtcNow().AddHours(12), stored.ExpiresAt);
        Assert.False(Contains(stored.Payload, CustomerCookieSignIn.IdToken));
        Assert.False(Contains(stored.Payload, CustomerCookieSignIn.Subject));
    }

    [Fact]
    public async Task CustomerLogout_TicketPastLoweredLifetime_RemovesStoredSession()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_800_000_000));
        await using var original = ClockedApplication(clock);
        using var client = BrowserClient(original);
        var cookie = await SignInAsync(client, cancellationToken);
        var key = Assert.Single(CookieTickets(original).Unprotect(cookie)!.Principal.Claims).Value;
        clock.Advance(TimeSpan.FromHours(5));
        await using var lowered = ClockedApplication(clock, "04:00:00");

        using var session = await SendWithCookieAsync(lowered, cookie, cancellationToken);
        Assert.NotNull(await FindStoredSessionAsync(key, cancellationToken));
        using var logout = await SendWithCookieAsync(
            lowered,
            cookie,
            cancellationToken,
            HttpMethod.Post,
            "/auth/logout"
        );

        Assert.Equal(HttpStatusCode.Unauthorized, session.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.DoesNotContain("/auth/login", logout.Headers.Location?.ToString());
        Assert.Null(await FindStoredSessionAsync(key, cancellationToken));
    }

    [Fact]
    public async Task CustomerSession_SignIn_DeletesExpiredSessions()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new SessionClock(DateTimeOffset.FromUnixTimeSeconds(1_900_000_000));
        await using var application = ClockedApplication(clock);
        List<string> expired = [];
        for (var i = 0; i < 3; i++)
        {
            using var client = BrowserClient(application);
            var cookie = await SignInAsync(client, cancellationToken);
            expired.Add(
                Assert.Single(CookieTickets(application).Unprotect(cookie)!.Principal.Claims).Value
            );
        }

        foreach (var key in expired)
            Assert.NotNull(await FindStoredSessionAsync(key, cancellationToken));

        clock.Advance(TimeSpan.FromHours(12));
        using var next = BrowserClient(application);
        await SignInAsync(next, cancellationToken);

        foreach (var key in expired)
            Assert.Null(await FindStoredSessionAsync(key, cancellationToken));
    }

    private static HttpClient BrowserClient(
        WebApplicationFactory<Program> application,
        bool handleCookies = true
    ) =>
        application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
                HandleCookies = handleCookies,
            }
        );

    private static async Task<string> SignInAsync(
        HttpClient client,
        CancellationToken cancellationToken
    )
    {
        using var signIn = await client.PostAsync(
            CustomerCookieSignIn.Path,
            null,
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);

        return CustomerCookieSignIn.ReadCookie(signIn, "__Host-umbrine")!;
    }

    private static async Task<HttpResponseMessage> LogoutAsync(
        HttpClient client,
        CancellationToken cancellationToken
    )
    {
        var session = await client.GetFromJsonAsync<JsonElement>("/api/session", cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/logout");
        request.Headers.Add("X-CSRF-TOKEN", session.GetProperty("csrfToken").GetString());

        return await client.SendAsync(request, cancellationToken);
    }

    // A separate client presents a copy of the cookie, as another browser or a replay would.
    private static async Task<HttpResponseMessage> SendWithCookieAsync(
        WebApplicationFactory<Program> application,
        string cookie,
        CancellationToken cancellationToken,
        HttpMethod? method = null,
        string path = "/api/session"
    )
    {
        using var client = BrowserClient(application, handleCookies: false);
        using var request = new HttpRequestMessage(method ?? HttpMethod.Get, path);
        request.Headers.Add("Cookie", $"__Host-umbrine={cookie}");

        return await client.SendAsync(request, cancellationToken);
    }

    private static ISecureDataFormat<AuthenticationTicket> CookieTickets(
        WebApplicationFactory<Program> application
    ) =>
        application
            .Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme)
            .TicketDataFormat;

    private async Task<StoredSession?> FindStoredSessionAsync(
        string key,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT "UserId", "Payload", "IssuedAt", "ExpiresAt"
            FROM access.customer_sessions
            WHERE "KeyHash" = @hash
            """,
            connection
        );
        command.Parameters.AddWithValue(
            "hash",
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)))
        );
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new StoredSession(
            reader.IsDBNull(0) ? null : reader.GetGuid(0),
            reader.GetFieldValue<byte[]>(1),
            reader.GetFieldValue<DateTimeOffset>(2),
            reader.GetFieldValue<DateTimeOffset>(3)
        );
    }

    private static bool Contains(byte[] payload, string text) =>
        payload.AsSpan().IndexOf(Encoding.UTF8.GetBytes(text)) >= 0;

    private sealed record StoredSession(
        Guid? UserId,
        byte[] Payload,
        DateTimeOffset IssuedAt,
        DateTimeOffset ExpiresAt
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
}
