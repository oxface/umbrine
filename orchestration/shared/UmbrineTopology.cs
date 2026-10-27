using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

internal static class UmbrineTopology
{
    internal static void Configure(IDistributedApplicationBuilder builder, bool e2e)
    {
        var repository = Path.GetFullPath("../..", builder.AppHostDirectory);
        IResourceBuilder<ParameterResource> Secret(string name) =>
            builder.AddParameter(
                name,
                new GenerateParameterDefault { MinLength = 32, Special = false },
                secret: true,
                persist: !e2e
            );

        // Explicit names preserve existing development data after moving this AppHost.
        var postgres = builder
            .AddPostgres("postgres", password: Secret("postgres-password"))
            .WithImageTag("18.6");
        if (!e2e)
        {
            postgres.WithDataVolume("apphost-a4ac690c39-postgres-data").WithPgAdmin();
        }

        var database = postgres.AddDatabase("umbrine", e2e ? "umbrine_e2e" : "umbrine");
        var runtimePassword = Secret("access-runtime-password");
        var endpoint = postgres.Resource.PrimaryEndpoint;
        var runtime = builder.AddConnectionString(
            "access-runtime",
            ReferenceExpression.Create(
                $"Host={endpoint.Property(EndpointProperty.Host)};Port={endpoint.Property(EndpointProperty.Port)};Database={database.Resource.DatabaseName};Username=umbrine_access"
            )
        );
        var blobs = builder
            .AddAzureStorage("storage")
            .RunAsEmulator(emulator =>
            {
                if (!e2e)
                    emulator.WithDataVolume("apphost-a4ac690c39-storage-data");
            })
            .AddBlobs("data-protection");
        var migrator = builder
            .AddProject(
                "migrator",
                Path.Combine(repository, "src/Umbrine.Migrator/Umbrine.Migrator.csproj"),
                launchProfileName: null
            )
            .WithReference(database, connectionName: "Setup")
            .WithReference(blobs, connectionName: "DataProtection")
            .WithEnvironment("Runtime__AccessPassword", runtimePassword)
            .WaitFor(database)
            .WaitFor(blobs);
        var server = builder
            .AddProject(
                "server",
                Path.Combine(repository, "src/Umbrine.Server/Umbrine.Server.csproj"),
                launchProfileName: null
            )
            .WithReference(runtime, connectionName: "Access")
            .WithReference(blobs, connectionName: "DataProtection")
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
            .WithEnvironment("Runtime__AccessPassword", runtimePassword)
            // Stable issuer/callback ports preserve external identity mappings and imported realm settings across restarts.
            .WithHttpEndpoint(name: "http")
            .WithHttpsEndpoint(port: e2e ? 18444 : 17444, name: "https")
            .WithHttpHealthCheck("/health")
            .WaitForCompletion(migrator);
#pragma warning disable ASPIRECERTIFICATES001 // Aspire manages the local Vite HTTPS certificate.
        var web = builder
            .AddViteApp("web", Path.Combine(repository, "apps/organization"))
            .WithPnpm(install: false)
            .WithHttpsEndpoint(port: e2e ? 18443 : 17443, env: "PORT")
            .WithHttpsDeveloperCertificate()
            .WithEnvironment("API_HTTPS", server.GetEndpoint("https"))
            .WaitFor(server);
#pragma warning restore ASPIRECERTIFICATES001
        var clientSecret = Secret("oidc-client-secret");
        var identity = builder
            .AddKeycloak(
                "identity",
                port: e2e ? 18081 : 17081,
                adminPassword: Secret("keycloak-password")
            )
            .WithImageTag("26.8.0")
            .WithRealmImport(Path.Combine(builder.AppHostDirectory, "Keycloak"))
            .WithEnvironment("UMBRINE_CLIENT_SECRET", clientSecret)
            .WithEnvironment(
                "UMBRINE_CALLBACK",
                ReferenceExpression.Create(
                    $"{web.GetEndpoint("https", KnownNetworkIdentifiers.LocalhostNetwork)}/signin-oidc"
                )
            )
            .WithEnvironment(
                "UMBRINE_LOGOUT_CALLBACK",
                ReferenceExpression.Create(
                    $"{web.GetEndpoint("https", KnownNetworkIdentifiers.LocalhostNetwork)}/signout-callback-oidc"
                )
            );
        if (!e2e)
        {
            identity.WithDataVolume("apphost-a4ac690c39-identity-data");
        }

        server
            .WithEnvironment(
                "Oidc__Authority",
                ReferenceExpression.Create($"{identity.GetEndpoint("http")}/realms/umbrine")
            )
            .WithEnvironment("Oidc__ClientId", "umbrine-customer")
            .WithEnvironment("Oidc__ClientSecret", clientSecret)
            .WaitFor(identity);
    }
}
