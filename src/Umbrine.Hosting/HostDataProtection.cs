using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Umbrine.Hosting;

public static class HostDataProtection
{
    /// <summary>
    /// Configures the host's own Data Protection ring, which protects its cookies and antiforgery
    /// tokens. Keys live at <c>DataProtection:BlobUri</c> or in <paramref name="container"/> of
    /// <c>ConnectionStrings:DataProtection</c>.
    /// </summary>
    public static void Configure(
        IHostApplicationBuilder builder,
        string application,
        string container,
        bool generatingOpenApi = false
    )
    {
        var protection = builder.Services.AddDataProtection().SetApplicationName(application);
        if (UsesEphemeralKeys(builder, generatingOpenApi))
            protection.UseEphemeralDataProtectionProvider();
        else
            protection.PersistKeysToAzureBlobStorage(
                CreateKeyBlob(builder.Configuration, "DataProtection", container)
            );
    }

    // Only isolated test hosts and native build-time OpenAPI generation run without stored keys.
    internal static bool UsesEphemeralKeys(
        IHostApplicationBuilder builder,
        bool generatingOpenApi
    ) => generatingOpenApi || builder.Environment.IsEnvironment("Testing");

    /// <summary>
    /// Selects one ring's key blob: <c>{name}:BlobUri</c> with managed identity, otherwise
    /// <c>key-ring.xml</c> in <paramref name="container"/> of <c>ConnectionStrings:{name}</c>.
    /// </summary>
    internal static BlobClient CreateKeyBlob(
        IConfiguration configuration,
        string name,
        string container
    )
    {
        if (configuration[$"{name}:BlobUri"] is { Length: > 0 } uri)
            return new BlobClient(new Uri(uri), new DefaultAzureCredential());

        if (configuration.GetConnectionString(name) is { Length: > 0 } storage)
            return new BlobClient(storage, container, "key-ring.xml");

        throw new InvalidOperationException(
            $"Configure {name}:BlobUri or ConnectionStrings:{name}. Run through the Aspire AppHost for local development."
        );
    }
}
