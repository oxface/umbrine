using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbrine.Workforce;

namespace Umbrine.IntegrationTests;

internal sealed class OperatorApplication(string connection)
    : WebApplicationFactory<OperatorProgram>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Operator", connection);
        builder.UseSetting("Oidc:Authority", "https://workforce.test");
        builder.UseSetting("Oidc:ClientId", "workforce");
        builder.ConfigureServices(services =>
            services
                .AddAuthentication(options => options.DefaultAuthenticateScheme = "TestWorkforce")
                .AddScheme<AuthenticationSchemeOptions, StaffTestAuthentication>(
                    "TestWorkforce",
                    _ => { }
                )
        );
    }

    private sealed class StaffTestAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (Request.Headers["Test-Subject"].FirstOrDefault() is not { } subject)
                return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity(
                [
                    new Claim(
                        "iss",
                        Request.Headers["Test-Issuer"].FirstOrDefault() ?? "https://workforce.test"
                    ),
                    new Claim("sub", subject),
                    new Claim("name", Request.Headers["Test-Name"].FirstOrDefault() ?? subject),
                ],
                Scheme.Name,
                "name",
                "roles"
            );
            foreach (
                var role in Request
                    .Headers["Test-Roles"]
                    .ToString()
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
            )
                identity.AddClaim(new Claim("roles", role));
            return Task.FromResult(
                AuthenticateResult.Success(
                    new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)
                )
            );
        }
    }
}
