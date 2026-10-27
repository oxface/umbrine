using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.DataProtection;

namespace Umbrine.Server;

internal static class CustomerDataProtection
{
    internal static void Configure(WebApplicationBuilder builder, bool generatingOpenApi)
    {
        var configuration = builder.Configuration;
        var protection = builder
            .Services.AddDataProtection()
            .SetApplicationName("Umbrine.Customer");
        if (generatingOpenApi || builder.Environment.IsEnvironment("Testing"))
            protection.UseEphemeralDataProtectionProvider();
        else if (configuration["DataProtection:BlobUri"] is { Length: > 0 } uri)
            protection.PersistKeysToAzureBlobStorage(
                new BlobClient(new Uri(uri), new DefaultAzureCredential())
            );
        else if (configuration.GetConnectionString("DataProtection") is { Length: > 0 } storage)
            protection.PersistKeysToAzureBlobStorage(storage, "customer-keys", "key-ring.xml");
        else
            throw new InvalidOperationException(
                "Configure DataProtection:BlobUri or ConnectionStrings:DataProtection. Run through the Aspire AppHost for local development."
            );
    }
}
