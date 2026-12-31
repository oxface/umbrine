using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Umbrine.Access.Contracts;

namespace Umbrine.Hosting;

/// <summary>
/// The invitation ring protects queued invitation email content between the customer Server and
/// the invitation Worker. It has its own application discriminator and key storage:
/// <c>InvitationProtection:BlobUri</c>, or <c>invitation-keys/key-ring.xml</c> in
/// <c>ConnectionStrings:InvitationProtection</c>. Its keys cannot read or issue customer cookies,
/// antiforgery tokens or sessions, so a host holding only this ring is no customer web authority.
/// </summary>
public static class InvitationProtection
{
    /// <summary>
    /// Application discriminator of the ring and service key of its
    /// <see cref="IDataProtectionProvider"/>.
    /// </summary>
    public const string Name = "Umbrine.Invitations";

    /// <summary>
    /// Registers the invitation email protector over the keyed invitation provider. Hosts get
    /// that provider from <see cref="Configure"/>; isolated tests register their own.
    /// </summary>
    public static IServiceCollection AddInvitationEmailProtection(
        this IServiceCollection services
    ) => services.AddSingleton<IInvitationEmailProtector, InvitationEmailProtector>();

    public static void Configure(IHostApplicationBuilder builder, bool generatingOpenApi = false)
    {
        var services = builder.Services;
        services.AddInvitationEmailProtection();
        if (HostDataProtection.UsesEphemeralKeys(builder, generatingOpenApi))
        {
            services.AddKeyedSingleton<IDataProtectionProvider>(Name, (provider, _) =>
                new EphemeralDataProtectionProvider(provider.GetRequiredService<ILoggerFactory>())
            );
            return;
        }

        var keys = HostDataProtection.CreateKeyBlob(
            builder.Configuration,
            "InvitationProtection",
            "invitation-keys"
        );
        services.AddSingleton(
            new InvitationKeyStorage(protection => protection.PersistKeysToAzureBlobStorage(keys))
        );
        services.AddSingleton<InvitationKeyRing>();
        services.AddKeyedSingleton<IDataProtectionProvider>(Name, (provider, _) =>
            provider.GetRequiredService<InvitationKeyRing>().Provider
        );
    }
}

/// <summary>
/// Selects where the invitation ring keeps its keys. <see cref="InvitationProtection.Configure"/>
/// registers the configured Blob storage; an isolated test host may replace it.
/// </summary>
public sealed record InvitationKeyStorage(Action<IDataProtectionBuilder> Persist);

/// <summary>
/// Builds the invitation ring in its own service container, the way native
/// <c>DataProtectionProvider.Create</c> does, so it never shares the host's default Data
/// Protection services or key manager. Disposed with the host.
/// </summary>
internal sealed class InvitationKeyRing : IDisposable
{
    private readonly ServiceProvider services;

    public InvitationKeyRing(InvitationKeyStorage storage, ILoggerFactory loggers)
    {
        var ring = new ServiceCollection();
        ring.AddSingleton(loggers);
        ring.AddLogging();
        storage.Persist(ring.AddDataProtection().SetApplicationName(InvitationProtection.Name));
        services = ring.BuildServiceProvider();
        Provider = services.GetRequiredService<IDataProtectionProvider>();
    }

    internal IDataProtectionProvider Provider { get; }

    public void Dispose() => services.Dispose();
}
