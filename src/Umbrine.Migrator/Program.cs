using Azure.Storage.Blobs;
using Umbrine.Access;
using Umbrine.Access.Persistence.Setup;

var builder = Host.CreateApplicationBuilder(args);
var setup =
    builder.Configuration.GetConnectionString("Setup")
    ?? throw new InvalidOperationException(
        "Configure ConnectionStrings:Setup for the finite migrator."
    );

builder.Services.AddAccessPersistence(setup);
using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();

// Hosts choose which modules participate; modules own their migrations and grants.
await AccessDatabaseSetup.ApplyAsync(
    scope.ServiceProvider,
    setup,
    builder.Configuration["Runtime:AccessPassword"],
    builder.Configuration["Runtime:AccessWorkerPassword"],
    CancellationToken.None
);

if (builder.Configuration.GetConnectionString("DataProtection") is { Length: > 0 } storage)
{
    await new BlobServiceClient(storage)
        .GetBlobContainerClient("customer-keys")
        .CreateIfNotExistsAsync();
}

Console.WriteLine("Selected module migrations and host provisioning completed.");
