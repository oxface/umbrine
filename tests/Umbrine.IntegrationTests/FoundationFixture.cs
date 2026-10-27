using System.Diagnostics;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Gloaming.ActorIdentity;
using Gloaming.Tenancy;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.IntegrationTests;

public sealed class FoundationFixture : IAsyncLifetime
{
    private readonly string databaseName = $"umbrine_test_{Guid.NewGuid():N}";
    private string administration = null!;
    public string ConnectionString { get; private set; } = null!;
    public string SetupConnectionString { get; private set; } = null!;
    public FoundationApplication Application { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        administration =
            Environment.GetEnvironmentVariable("UMBRINE_TEST_POSTGRES")
            ?? throw new InvalidOperationException(
                "Set UMBRINE_TEST_POSTGRES to a disposable PostgreSQL server with CREATE DATABASE rights. Integration tests never skip database checks."
            );
        await using var connection = new NpgsqlConnection(administration);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE {databaseName}", connection);
        await create.ExecuteNonQueryAsync();
        SetupConnectionString = new NpgsqlConnectionStringBuilder(administration)
        {
            Database = databaseName,
        }.ConnectionString;
        var password = Guid.NewGuid().ToString("N");
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "Umbrine.slnx")))
            directory =
                directory.Parent
                ?? throw new InvalidOperationException("Cannot locate solution root.");
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var migrator = Path.Combine(
            directory.FullName,
            "src",
            "Umbrine.Migrator",
            "bin",
            configuration,
            "net10.0",
            "Umbrine.Migrator.dll"
        );
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add(migrator);
        start.Environment["ConnectionStrings__Setup"] = SetupConnectionString;
        start.Environment["Runtime__AccessPassword"] = password;
        start.Environment.Remove("ConnectionStrings__DataProtection");
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                $"Finite migrator failed: {await output}\n{await error}"
            );
        ConnectionString = new NpgsqlConnectionStringBuilder(SetupConnectionString)
        {
            Username = "umbrine_access",
            Password = password,
        }.ConnectionString;
        Application = new FoundationApplication(ConnectionString);
    }

    public async ValueTask DisposeAsync()
    {
        if (Application is not null)
            await Application.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        if (administration is null)
            return;
        await using var connection = new NpgsqlConnection(administration);
        await connection.OpenAsync();
        await using var drop = new NpgsqlCommand(
            $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)",
            connection
        );
        await drop.ExecuteNonQueryAsync();
    }

    public HttpClient Client(string? subject = null)
    {
        var client = Application.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        if (subject is not null)
            client.DefaultRequestHeaders.Add("Test-Subject", subject);
        return client;
    }

    public async Task<ApplicationUser> Account(string subject)
    {
        await using var provider = Services(Guid.Empty, null);
        return await provider
            .GetRequiredService<IAccountDirectory>()
            .FindOrRegisterAsync(
                new ExternalIdentity("https://identity.test", subject),
                subject,
                CancellationToken.None
            );
    }

    public ServiceProvider Services(Guid user, Guid? organization)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAccessModule(ConnectionString);
        services.AddSingleton<IActorContextAccessor>(new TestActor(user));
        services.AddSingleton<ITenantContextAccessor>(new TestTenant(organization));
        return services.BuildServiceProvider();
    }

    private sealed class TestActor(Guid user) : IActorContextAccessor
    {
        public ActorContext Current => new(Actor.Human(new ActorId(user.ToString("D"))));
    }

    private sealed class TestTenant(Guid? organization) : ITenantContextAccessor
    {
        public TenantContext Current =>
            organization is { } id
                ? TenantContext.ForTenant(new TenantId(id.ToString("D")))
                : TenantContext.Tenantless();
    }
}

public sealed class FoundationApplication(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Access", connectionString);
        builder.UseSetting("Oidc:Authority", "https://identity.test");
        builder.UseSetting("Oidc:ClientId", "test");
        builder.ConfigureServices(services =>
            services
                .AddAuthentication(options => options.DefaultAuthenticateScheme = "Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthentication>("Test", _ => { })
        );
    }

    private sealed class TestAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var subject = Request.Headers["Test-Subject"].ToString();
            if (string.IsNullOrEmpty(subject))
                return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity(
                [
                    new Claim("iss", "https://identity.test"),
                    new Claim("sub", subject),
                    new Claim(ClaimTypes.NameIdentifier, subject),
                    new Claim("name", subject),
                ],
                Scheme.Name
            );
            return Task.FromResult(
                AuthenticateResult.Success(
                    new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)
                )
            );
        }
    }
}
