using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;

namespace Umbrine.Orchestration;

internal static class CustomerApplications
{
    internal static void ConfigureBackend(
        IResourceBuilder<ProjectResource> server,
        IResourceBuilder<ProjectResource> migrator,
        IResourceBuilder<ProjectResource> worker,
        DataResources infrastructure,
        AppHostProfile profile
    )
    {
        migrator
            .WithReference(infrastructure.Database, connectionName: "Setup")
            .WithReference(infrastructure.DataProtection, connectionName: "DataProtection")
            .WithEnvironment("Runtime__AccessPassword", infrastructure.RuntimePassword)
            .WithEnvironment("Runtime__AccessWorkerPassword", infrastructure.WorkerPassword)
            .WaitFor(infrastructure.Database)
            .WaitFor(infrastructure.DataProtection);

        worker
            .WithReference(infrastructure.WorkerConnection, connectionName: "Access")
            .WithReference(infrastructure.DataProtection, connectionName: "DataProtection")
            .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
            .WithEnvironment("Runtime__AccessWorkerPassword", infrastructure.WorkerPassword)
            .WaitForCompletion(migrator);

        server
            .WithReference(infrastructure.RuntimeConnection, connectionName: "Access")
            .WithReference(infrastructure.DataProtection, connectionName: "DataProtection")
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
            .WithEnvironment("Runtime__AccessPassword", infrastructure.RuntimePassword)
            .WithHttpEndpoint(name: "http")
            .WithHttpsEndpoint(port: profile.ServerHttpsPort, name: "https")
            .WithHttpHealthCheck("/health")
            .WaitForCompletion(migrator);
    }

    internal static IResourceBuilder<ViteAppResource> AddOrganizationPortal(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server,
        AppHostProfile profile
    )
    {
        var repository = Path.GetFullPath("../..", builder.AppHostDirectory);

#pragma warning disable ASPIRECERTIFICATES001 // Aspire manages the local Vite HTTPS certificate.
        return builder
            .AddViteApp("organization-portal", Path.Combine(repository, "apps/organization"))
            .WithPnpm(install: false)
            .WithHttpsEndpoint(port: profile.OrganizationPortalHttpsPort, env: "PORT")
            .WithHttpsDeveloperCertificate()
            .WithEnvironment("API_HTTPS", server.GetEndpoint("https"))
            .WaitFor(server);
#pragma warning restore ASPIRECERTIFICATES001
    }
}
