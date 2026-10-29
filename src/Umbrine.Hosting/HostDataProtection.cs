using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Umbrine.Hosting;

public static class HostDataProtection
{
    public static void Configure(
        IHostApplicationBuilder builder,
        string application,
        string container,
        bool generatingOpenApi = false
    )
    {
        var configuration = builder.Configuration;
        var protection = builder.Services.AddDataProtection().SetApplicationName(application);
        if (generatingOpenApi || builder.Environment.IsEnvironment("Testing"))
            protection.UseEphemeralDataProtectionProvider();
        else if (configuration["DataProtection:BlobUri"] is { Length: > 0 } uri)
            protection.PersistKeysToAzureBlobStorage(
                new BlobClient(new Uri(uri), new DefaultAzureCredential())
            );
        else if (configuration.GetConnectionString("DataProtection") is { Length: > 0 } storage)
            protection.PersistKeysToAzureBlobStorage(storage, container, "key-ring.xml");
        else
            throw new InvalidOperationException(
                "Configure DataProtection:BlobUri or ConnectionStrings:DataProtection. Run through the Aspire AppHost for local development."
            );
    }
}
