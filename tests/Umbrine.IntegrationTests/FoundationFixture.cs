using System.Diagnostics;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Xml.Linq;
using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Messaging;
using Gloaming.Messaging.EntityFrameworkCore;
using Gloaming.Tenancy;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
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
using Umbrine.Growth;
using Umbrine.Handbook;
using Umbrine.Hiring;
using Umbrine.Hosting;
using Umbrine.Inference;
using Umbrine.Inference.Allowance;
using Umbrine.Personnel;
using Umbrine.Projects;

namespace Umbrine.IntegrationTests;

public sealed class FoundationFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(2);
    private readonly string databaseName = $"umbrine_test_{Guid.NewGuid():N}";
    private string? administration;
    private IDistributedApplicationTestingBuilder? postgresBuilder;
    private DistributedApplication? postgresApp;
    private readonly IDataProtectionProvider protection = new EphemeralDataProtectionProvider();
    public InferenceTestClients InferenceClients { get; } = new();
    public RecordingInvitationEmailSender Emails { get; } = new();
    public string OperatorConnectionString { get; private set; } = null!;
    public string WorkerConnectionString { get; private set; } = null!;
    public string ConnectionString { get; private set; } = null!;
    public string SetupConnectionString { get; private set; } = null!;
    public FoundationApplication Application { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        startup.CancelAfter(StartupTimeout);
        var cancellationToken = startup.Token;
        administration = Environment.GetEnvironmentVariable("UMBRINE_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(administration))
        {
            postgresBuilder =
                await DistributedApplicationTestingBuilder.CreateAsync<global::Projects.Umbrine_Integration_AppHost>(
                    ["--environment=Development"],
                    cancellationToken
                );
            postgresApp = await postgresBuilder.BuildAsync(cancellationToken);
            await postgresApp.StartAsync(cancellationToken);
            await postgresApp.ResourceNotifications.WaitForResourceHealthyAsync(
                "postgres",
                cancellationToken
            );
            administration = await postgresApp.GetConnectionStringAsync(
                "postgres",
                cancellationToken
            )
                ?? throw new InvalidOperationException(
                    "The integration AppHost did not supply a PostgreSQL connection string."
                );
        }

        await using var connection = new NpgsqlConnection(administration);
        await connection.OpenAsync(cancellationToken);
        await using var create = new NpgsqlCommand($"CREATE DATABASE {databaseName}", connection);
        await create.ExecuteNonQueryAsync(cancellationToken);
        SetupConnectionString = new NpgsqlConnectionStringBuilder(administration)
        {
            Database = databaseName,
        }.ConnectionString;
        var password = Guid.NewGuid().ToString("N");
        var operatorPassword = Guid.NewGuid().ToString("N");
        var workerPassword = Guid.NewGuid().ToString("N");
        await RunMigratorProcessAsync(
            SetupConnectionString,
            cancellationToken,
            operatorPassword,
            password,
            workerPassword
        );
        ConnectionString = new NpgsqlConnectionStringBuilder(SetupConnectionString)
        {
            Username = "umbrine_customer",
            Password = password,
        }.ConnectionString;
        OperatorConnectionString = new NpgsqlConnectionStringBuilder(SetupConnectionString)
        {
            Username = "umbrine_operator",
            Password = operatorPassword,
        }.ConnectionString;
        WorkerConnectionString = new NpgsqlConnectionStringBuilder(SetupConnectionString)
        {
            Username = "umbrine_access_worker",
            Password = workerPassword,
        }.ConnectionString;
        await SetInferenceLimitAsync("installation", 100000, 10000000000, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        Application = new FoundationApplication(ConnectionString, protection);
    }

    internal static Task RunMigratorAsync(string setupConnectionString, TimeSpan? timeout = null) =>
        RunMigratorProcessAsync(
            setupConnectionString,
            TestContext.Current.CancellationToken,
            timeout: timeout
        );

    /// <summary>Runs the migrator again on this fixture's database, with its customer password.</summary>
    internal Task RerunMigratorAsync() =>
        RunMigratorProcessAsync(
            SetupConnectionString,
            TestContext.Current.CancellationToken,
            customerPassword: new NpgsqlConnectionStringBuilder(ConnectionString).Password
        );

    /// <summary>Counts the transactions that any customer connection to this database holds open.</summary>
    internal async Task<long> CountOpenCustomerTransactionsAsync(
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(SetupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            SELECT count(*) FROM pg_stat_activity
            WHERE datname = current_database() AND usename = 'umbrine_customer'
              AND xact_start IS NOT NULL
            """,
            connection
        );
        return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private static async Task RunMigratorProcessAsync(
        string setupConnectionString,
        CancellationToken cancellationToken,
        string? operatorPassword = null,
        string? customerPassword = null,
        string? workerPassword = null,
        TimeSpan? timeout = null
    )
    {
        using var deadline = new CancellationTokenSource(timeout ?? StartupTimeout);
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(
            deadline.Token,
            cancellationToken
        );
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "Umbrine.slnx")))
            directory = directory.Parent
                ?? throw new InvalidOperationException("Cannot locate solution root.");
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var migrator = Path.Combine(
            directory.FullName,
            "src",
            "Umbrine.Migrator",
            "bin",
            configuration,
            "net11.0",
            "Umbrine.Migrator.dll"
        );
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add(migrator);
        start.Environment["ConnectionStrings__Setup"] = setupConnectionString;
        start.Environment["Runtime__OperatorPassword"] = operatorPassword ?? "";
        start.Environment["Runtime__CustomerPassword"] = customerPassword ?? "";
        start.Environment["Runtime__AccessWorkerPassword"] = workerPassword ?? "";
        start.Environment.Remove("ConnectionStrings__DataProtection");
        stopping.Token.ThrowIfCancellationRequested();
        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Could not start the finite migrator.");
        var output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await process.WaitForExitAsync(stopping.Token);
        }
        catch (OperationCanceledException exception) when (deadline.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"Finite migrator did not exit within {timeout ?? StartupTimeout}.",
                exception
            );
        }
        finally
        {
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException) when (process.HasExited)
                {
                    // The migrator exited between the check and the kill.
                }

                await process.WaitForExitAsync(CancellationToken.None);
            }

            await Task.WhenAll(output, error);
        }

        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                $"Finite migrator failed: {await output}\n{await error}"
            );
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (Application is not null)
                await Application.DisposeAsync();

            NpgsqlConnection.ClearAllPools();
            if (string.IsNullOrWhiteSpace(administration))
                return;

            await using var connection = new NpgsqlConnection(administration);
            await connection.OpenAsync();
            await using var drop = new NpgsqlCommand(
                $"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)",
                connection
            );
            await drop.ExecuteNonQueryAsync();
        }
        finally
        {
            try
            {
                if (postgresApp is not null)
                    await postgresApp.DisposeAsync();
            }
            finally
            {
                if (postgresBuilder is not null)
                    await postgresBuilder.DisposeAsync();
            }
        }
    }

    public HttpClient Client(
        string? subject = null,
        string? email = null,
        bool emailVerified = true
    )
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
        if (email is not null)
        {
            client.DefaultRequestHeaders.Add("Test-Email", email);
            client.DefaultRequestHeaders.Add("Test-Email-Verified", emailVerified.ToString());
        }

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

    public Task SetInferenceLimit(string scope, int calls, long tokens) =>
        SetInferenceLimitAsync(scope, calls, tokens, TestContext.Current.CancellationToken);

    private async Task SetInferenceLimitAsync(
        string scope,
        int calls,
        long tokens,
        CancellationToken cancellationToken
    )
    {
        await using var connection = new NpgsqlConnection(SetupConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO inference.limits ("Scope", "MonthlyCalls", "MonthlyTokens")
            VALUES (@scope, @calls, @tokens)
            ON CONFLICT ("Scope") DO UPDATE
            SET "MonthlyCalls" = EXCLUDED."MonthlyCalls", "MonthlyTokens" = EXCLUDED."MonthlyTokens"
            """,
            connection
        );
        command.Parameters.AddWithValue("scope", scope);
        command.Parameters.AddWithValue("calls", calls);
        command.Parameters.AddWithValue("tokens", tokens);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    internal async Task AdmitAdministratorSuccessorAsync(
        Guid ownerId,
        Guid organizationId,
        CancellationToken cancellationToken
    )
    {
        var successor = await Account(Guid.NewGuid().ToString("D"));
        var email = $"{successor.Id:N}@example.test";
        await using var owner = Services(ownerId, organizationId);
        var invitation = await owner
            .GetRequiredService<IOrganizationInvitations>()
            .CreateAsync(email, cancellationToken);
        await using var invited = Services(successor.Id, null, email);
        await invited
            .GetRequiredService<IOrganizationInvitations>()
            .AcceptAsync(invitation.Token, cancellationToken);

        var access = owner.GetRequiredService<IOrganizationAccess>();
        await access.ChangeTechnicalAdministrationAsync(
            successor.Id,
            new(1, true),
            cancellationToken
        );
        await access.ChangeBusinessGrantAuthorityAsync(
            successor.Id,
            new(2, true),
            cancellationToken
        );
    }

    public ServiceProvider Services(
        Guid user,
        Guid? organization,
        string? verifiedEmail = null,
        TimeProvider? clock = null,
        Action<IServiceCollection>? configureServices = null
    )
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAccessModule(ConnectionString);
        services.AddPersonnelModule(ConnectionString);
        services.AddHandbookModule(ConnectionString);
        services.AddHiringModule(ConnectionString);
        services.AddGrowthModule(ConnectionString);
        services.AddProjectsModule(ConnectionString);
        services.AddDbContext<InferenceUsageDbContext>(options =>
            options.UseNpgsql(ConnectionString, pg =>
                pg.MigrationsHistoryTable("__migrations", "inference")
            )
        );
        services.AddAuditSaveGuard<InferenceUsageDbContext>();
        services.AddScoped<IInferenceAllowance, InferenceAllowance>();
        services.AddSingleton<IInferenceChatClients>(InferenceClients);
        AddProtection(services);
        services.AddSingleton<IInvitationRecipient>(new TestRecipient(verifiedEmail));
        if (clock is not null)
            services.AddSingleton(clock);
        services.AddSingleton<IActorContextAccessor>(new TestActor(user));
        services.AddSingleton<ITenantContextAccessor>(new TestTenant(organization));
        configureServices?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private void AddProtection(IServiceCollection services)
    {
        services.AddInvitationEmailProtection();
        services.AddSingleton(protection);
    }

    public ServiceProvider DeliveryServices(ILoggerProvider? logs = null)
    {
        var services = new ServiceCollection();
        services.AddLogging(logging =>
        {
            if (logs is not null)
                logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs);
        });
        services.AddAccessDelivery(WorkerConnectionString, TimeSpan.Zero, TimeSpan.Zero);
        AddProtection(services);
        services.AddSingleton<IInvitationEmailSender>(Emails);
        return services.BuildServiceProvider();
    }

    public async Task DrainEmails()
    {
        while (true)
        {
            await using var provider = DeliveryServices();
            await using var scope = provider.CreateAsyncScope();
            var result = await DispatchNextEmailAsync(
                scope.ServiceProvider,
                CancellationToken.None
            );
            Assert.Equal(0, result.FailuresRecorded);
            if (result.Claimed == 0)
                return;
        }
    }

    /// <summary>Dispatches at most one message on the scope's own connection.</summary>
    internal static async Task<OutboxDispatchResult> DispatchNextEmailAsync(
        IServiceProvider services,
        CancellationToken cancellationToken
    )
    {
        var db = services.GetRequiredService<AccessDbContext>();
        var connection = await db.OpenDispatchConnectionAsync(cancellationToken);
        try
        {
            return await services
                .GetRequiredService<IOutboxDispatcher<AccessDbContext>>()
                .DispatchAsync(connection, 1, cancellationToken);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private sealed record TestRecipient(string? VerifiedEmail) : IInvitationRecipient;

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

public sealed class FoundationApplication(
    string connectionString,
    IDataProtectionProvider protection,
    string environment = "Testing",
    bool trustLocalEmail = false
) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("Oidc:TrustLocalEmail", trustLocalEmail.ToString());
        builder.UseSetting("ConnectionStrings:Customer", connectionString);
        builder.UseSetting("Oidc:Authority", "https://identity.test");
        builder.UseSetting("Oidc:ClientId", "test");
        // The test provider overrides storage; Development still exercises production registration guards.
        builder.UseSetting("ConnectionStrings:DataProtection", "UseDevelopmentStorage=true");
        builder.UseSetting("Email:SmtpHost", "localhost");
        builder.UseSetting("Email:FromAddress", "invitations@example.test");
        builder.UseSetting("Email:PublicOrigin", "https://localhost");
        builder.ConfigureServices(services =>
        {
            services.AddSingleton(protection);
            // Native key-ring startup must stay isolated too, including the Development-policy test host.
            services.Configure<KeyManagementOptions>(options =>
                options.XmlRepository = new TestKeyRepository()
            );
        });
        builder.ConfigureServices(services =>
            services
                .AddAuthentication(options => options.DefaultAuthenticateScheme = "Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthentication>("Test", _ => { })
        );
    }

    private sealed class TestKeyRepository : IXmlRepository
    {
        private readonly List<XElement> elements = [];

        public IReadOnlyCollection<XElement> GetAllElements()
        {
            lock (elements)
                return elements.Select(x => new XElement(x)).ToArray();
        }

        public void StoreElement(XElement element, string friendlyName)
        {
            lock (elements)
                elements.Add(new XElement(element));
        }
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
                    new Claim(
                        "iss",
                        Request.Headers["Test-Issuer"].FirstOrDefault() ?? "https://identity.test"
                    ),
                    new Claim("sub", subject),
                    new Claim(ClaimTypes.NameIdentifier, subject),
                    new Claim("name", subject),
                ],
                Scheme.Name
            );
            if (Request.Headers["Test-Email"] is { Count: > 0 } emails)
                foreach (var email in emails)
                    identity.AddClaim(new Claim("email", email!));
            if (Request.Headers["Test-Email-Verified"] is { Count: > 0 } verified)
                foreach (var value in verified)
                    identity.AddClaim(new Claim("email_verified", value!));
            return Task.FromResult(
                AuthenticateResult.Success(
                    new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)
                )
            );
        }
    }
}

public sealed class RecordingInvitationEmailSender : IInvitationEmailSender
{
    public bool IsAvailable { get; set; } = true;
    public System.Collections.Concurrent.ConcurrentQueue<Guid> DeliveryIds { get; } = new();
    public System.Collections.Concurrent.ConcurrentQueue<InvitationEmail> Messages { get; } = new();

    /// <summary>Gets the emails that the simulated outage refused.</summary>
    public System.Collections.Concurrent.ConcurrentQueue<InvitationEmail> Refused { get; } = new();

    public Task SendAsync(
        Guid deliveryId,
        InvitationEmail email,
        CancellationToken cancellationToken
    )
    {
        if (!IsAvailable)
        {
            Refused.Enqueue(email);
            throw new IOException("Simulated SMTP outage.");
        }

        Messages.Enqueue(email);
        DeliveryIds.Enqueue(deliveryId);
        return Task.CompletedTask;
    }
}
