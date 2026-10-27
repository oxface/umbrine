using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Umbrine.Access.Contracts;

namespace Umbrine.Hosting;

public static class CustomerDataProtection
{
    public static IServiceCollection AddInvitationEmailProtection(
        this IServiceCollection services
    ) => services.AddSingleton<IInvitationEmailProtector, InvitationEmailProtector>();

    public static void Configure(IHostApplicationBuilder builder, bool generatingOpenApi = false)
    {
        builder.Services.AddInvitationEmailProtection();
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
