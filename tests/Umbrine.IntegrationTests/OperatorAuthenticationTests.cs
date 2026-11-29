using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OperatorAuthenticationTests(FoundationFixture fixture)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WorkforceCookie_ContinuedActivity_ExpiresThirtyMinutesAfterSignIn(
        bool extendedTicketLifetime
    )
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var clock = new StaffSessionClock(DateTimeOffset.UtcNow);
        await using var application = new OperatorApplication(fixture.OperatorConnectionString);
        await using var cookies = application.WithWebHostBuilder(builder =>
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
            })
        );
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
        clock.Advance(TimeSpan.FromMinutes(16));
        await AssertAdmittedAsync();
        clock.Advance(TimeSpan.FromMinutes(13));
        await AssertAdmittedAsync();
        clock.Advance(TimeSpan.FromMinutes(2));
        using var expired = await client.GetAsync(
            "/api/operations/installation",
            cancellationToken
        );
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
    }

    private sealed class StaffSessionClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        internal void Advance(TimeSpan elapsed) => now += elapsed;
    }

    private sealed class StaffCookieSignIn(TimeProvider clock, bool extendedTicketLifetime)
        : IStartupFilter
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
                                new Claim("iss", "https://workforce.test"),
                                new Claim("sub", "operator-session-test"),
                                new Claim("name", "Session test operator"),
                                new Claim("roles", "umbrine.operations"),
                            ],
                            CookieAuthenticationDefaults.AuthenticationScheme,
                            "name",
                            "roles"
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
