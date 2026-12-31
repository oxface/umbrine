using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;

namespace Umbrine.Orchestration;

internal static class Infrastructure
{
    internal static DataResources Add(
        IDistributedApplicationBuilder builder,
        AppHostProfile profile
    )
    {
        var postgres = builder
            .AddPostgres(
                "postgres",
                password: AddSecret(builder, "postgres-password", profile),
                port: profile.PostgresPort
            )
            .WithImageTag("18.6");

        if (profile.PersistData)
        {
            // Preserve developer data across AppHost/project layout changes.
            postgres
                .WithDataVolume("apphost-a4ac690c39-postgres-data")
                .WithPgAdmin(admin => admin.WithHostPort(profile.PgAdminPort));
        }

        var database = postgres.AddDatabase("umbrine", profile.DatabaseName);
        var runtimePassword = AddSecret(builder, "customer-runtime-password", profile);
        var endpoint = postgres.Resource.PrimaryEndpoint;
        var runtime = builder.AddConnectionString(
            "customer-runtime",
            ReferenceExpression.Create(
                $"Host={endpoint.Property(EndpointProperty.Host)};Port={endpoint.Property(EndpointProperty.Port)};Database={database.Resource.DatabaseName};Username=umbrine_customer;Password={runtimePassword}"
            )
        );

        var workerPassword = AddSecret(builder, "access-worker-password", profile);
        var worker = builder.AddConnectionString(
            "access-worker",
            ReferenceExpression.Create(
                $"Host={endpoint.Property(EndpointProperty.Host)};Port={endpoint.Property(EndpointProperty.Port)};Database={database.Resource.DatabaseName};Username=umbrine_access_worker;Password={workerPassword}"
            )
        );

        var operatorPassword = AddSecret(builder, "operator-runtime-password", profile);
        var operations = builder.AddConnectionString(
            "operator-runtime",
            ReferenceExpression.Create(
                $"Host={endpoint.Property(EndpointProperty.Host)};Port={endpoint.Property(EndpointProperty.Port)};Database={database.Resource.DatabaseName};Username=umbrine_operator;Password={operatorPassword}"
            )
        );

        var storage = builder
            .AddAzureStorage("storage")
            .RunAsEmulator(emulator =>
            {
                if (profile.PersistData)
                    emulator.WithDataVolume("apphost-a4ac690c39-storage-data");

                if (profile.StorageBlobPort is { } blobPort)
                    emulator.WithBlobPort(blobPort);

                if (profile.StorageQueuePort is { } queuePort)
                    emulator.WithQueuePort(queuePort);

                if (profile.StorageTablePort is { } tablePort)
                    emulator.WithTablePort(tablePort);
            });

        // Separate key stores: the customer web ring (Server only) and the invitation ring
        // (Server and Worker). Deployment must grant each workload only its own container.
        var dataProtection = storage.AddBlobs("data-protection");
        var invitationProtection = storage.AddBlobs("invitation-protection");

        return new(
            database,
            runtime,
            runtimePassword,
            worker,
            workerPassword,
            operations,
            operatorPassword,
            dataProtection,
            invitationProtection
        );
    }

    internal static IResourceBuilder<ParameterResource> AddSecret(
        IDistributedApplicationBuilder builder,
        string name,
        AppHostProfile profile
    ) =>
        builder.AddParameter(
            name,
            new GenerateParameterDefault { MinLength = 32, Special = false },
            secret: true,
            persist: profile.PersistData
        );
}

internal sealed record DataResources(
    IResourceBuilder<PostgresDatabaseResource> Database,
    IResourceBuilder<ConnectionStringResource> RuntimeConnection,
    IResourceBuilder<ParameterResource> RuntimePassword,
    IResourceBuilder<ConnectionStringResource> WorkerConnection,
    IResourceBuilder<ParameterResource> WorkerPassword,
    IResourceBuilder<ConnectionStringResource> OperatorConnection,
    IResourceBuilder<ParameterResource> OperatorPassword,
    IResourceBuilder<AzureBlobStorageResource> DataProtection,
    IResourceBuilder<AzureBlobStorageResource> InvitationProtection
);
