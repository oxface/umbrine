using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Umbrine.Access.Contracts;
using Umbrine.Hosting;
using Umbrine.Worker;

namespace Umbrine.IntegrationTests;

/// <summary>
/// Both rings keep their keys side by side in one storage location, as one storage account does
/// in the AppHost. The worker host is also offered the customer store, as the former topology did.
/// </summary>
[Collection("Foundation")]
public sealed class KeyRingIsolationTests(FoundationFixture fixture) : IDisposable
{
    private readonly DirectoryInfo storage = Directory.CreateTempSubdirectory("umbrine-key-rings-");

    private DirectoryInfo CustomerKeys => storage.CreateSubdirectory("customer-keys");

    private DirectoryInfo InvitationKeys => storage.CreateSubdirectory("invitation-keys");

    public void Dispose() => storage.Delete(recursive: true);

    [Fact]
    public void WorkerHost_SharedKeyStorage_HoldsOnlyInvitationRing()
    {
        using var worker = BuildWorker();

        Assert.Null(worker.Services.GetService<IDataProtectionProvider>());
        Assert.Null(worker.Services.GetService<IKeyManager>());
        Assert.NotNull(
            worker.Services.GetKeyedService<IDataProtectionProvider>(InvitationProtection.Name)
        );
    }

    [Fact]
    public async Task WorkerKeyRing_CustomerCookieAndAntiforgery_CannotUnprotect()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var application = new FoundationApplication(
            fixture.ConnectionString,
            protection: null,
            environment: "Development"
        );
        await using var server = Server(application);
        using var client = server.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false,
            }
        );
        using var signIn = await client.PostAsync(
            CustomerCookieSignIn.Path,
            null,
            cancellationToken
        );
        using var session = await client.GetAsync("/api/session", cancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        var ticket = CustomerCookieSignIn.ReadCookie(signIn, "__Host-umbrine")!;
        var antiforgery = WebEncoders.Base64UrlDecode(
            CustomerCookieSignIn.ReadCookie(session, "__Host-umbrine-csrf")!
        );
        // Materialize the invitation ring's keys next to the customer keys.
        server.Services.GetRequiredService<IInvitationEmailProtector>().Protect(Email());

        using var worker = BuildWorker();
        IDataProtectionProvider?[] workerProviders =
        [
            worker.Services.GetRequiredKeyedService<IDataProtectionProvider>(
                InvitationProtection.Name
            ),
            worker.Services.GetService<IDataProtectionProvider>(),
            // Everything the worker's key material allows, even claiming the customer discriminator.
            DataProtectionProvider.Create(InvitationKeys, protection =>
                protection.SetApplicationName("Umbrine.Customer")
            ),
        ];

        foreach (var provider in workerProviders.OfType<IDataProtectionProvider>())
        {
            Assert.Null(CookieTickets(provider).Unprotect(ticket));
            Assert.ThrowsAny<CryptographicException>(() =>
                AntiforgeryTokens(provider).Unprotect(antiforgery)
            );
        }

        // Control: the same procedure with the customer ring's key material succeeds.
        var customer = DataProtectionProvider.Create(CustomerKeys, protection =>
            protection.SetApplicationName("Umbrine.Customer")
        );
        Assert.NotNull(CookieTickets(customer).Unprotect(ticket));
        Assert.NotEmpty(AntiforgeryTokens(customer).Unprotect(antiforgery));
    }

    [Fact]
    public async Task WorkerKeyRing_ServerInvitationCiphertext_Unprotects()
    {
        await using var application = new FoundationApplication(
            fixture.ConnectionString,
            protection: null,
            environment: "Development"
        );
        await using var server = Server(application);
        var email = Email();
        var ciphertext = server
            .Services.GetRequiredService<IInvitationEmailProtector>()
            .Protect(email);

        using var worker = BuildWorker();

        Assert.Equal(
            email,
            worker.Services.GetRequiredService<IInvitationEmailProtector>().Unprotect(ciphertext)
        );
        Assert.ThrowsAny<CryptographicException>(() =>
            server
                .Services.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("Umbrine.Access.InvitationEmail.v1")
                .Unprotect(ciphertext)
        );
    }

    private WebApplicationFactory<Program> Server(FoundationApplication application) =>
        application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.Configure<KeyManagementOptions>(options =>
                    options.XmlRepository = Repository(CustomerKeys)
                );
                services.AddSingleton(InvitationStorage());
                services.Configure<AuthenticationOptions>(options =>
                    options.DefaultAuthenticateScheme =
                        CookieAuthenticationDefaults.AuthenticationScheme
                );
                services.AddTransient<IStartupFilter>(_ => new CustomerCookieSignIn(
                    TimeProvider.System,
                    false
                ));
            })
        );

    private IHost BuildWorker()
    {
        var builder = WorkerProgram.CreateBuilder([
            "--environment=Development",
            $"--ConnectionStrings:Access={fixture.WorkerConnectionString}",
            "--ConnectionStrings:DataProtection=UseDevelopmentStorage=true",
            "--ConnectionStrings:InvitationProtection=UseDevelopmentStorage=true",
            "--Email:SmtpHost=localhost",
            "--Email:FromAddress=invitations@example.test",
            "--Email:PublicOrigin=https://localhost",
        ]);
        builder.Services.Configure<KeyManagementOptions>(options =>
            options.XmlRepository = Repository(CustomerKeys)
        );
        builder.Services.AddSingleton(InvitationStorage());
        return builder.Build();
    }

    private InvitationKeyStorage InvitationStorage() =>
        new(protection => protection.PersistKeysToFileSystem(InvitationKeys));

    private static FileSystemXmlRepository Repository(DirectoryInfo directory) =>
        new(directory, NullLoggerFactory.Instance);

    private static TicketDataFormat CookieTickets(IDataProtectionProvider provider) =>
        new(
            provider.CreateProtector(
                "Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationMiddleware",
                CookieAuthenticationDefaults.AuthenticationScheme,
                "v2"
            )
        );

    private static IDataProtector AntiforgeryTokens(IDataProtectionProvider provider) =>
        provider.CreateProtector("Microsoft.AspNetCore.Antiforgery.AntiforgeryToken.v1");

    private static InvitationEmail Email() =>
        new(
            "recipient@example.test",
            "Key rings",
            Guid.NewGuid().ToString("N"),
            DateTimeOffset.UnixEpoch.AddYears(60)
        );
}
