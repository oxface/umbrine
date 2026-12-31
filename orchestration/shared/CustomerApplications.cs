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
        ConfigureMigrator(migrator, infrastructure);
        ConfigureServer(server, migrator, infrastructure, profile);

        worker
            .WithReference(infrastructure.WorkerConnection, connectionName: "Access")
            .WithReference(
                infrastructure.InvitationProtection,
                connectionName: "InvitationProtection"
            )
            .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
            .WaitForCompletion(migrator);
    }

    internal static void ConfigureMigrator(
        IResourceBuilder<ProjectResource> migrator,
        DataResources infrastructure
    )
    {
        migrator
            .WithReference(infrastructure.Database, connectionName: "Setup")
            .WithReference(infrastructure.DataProtection, connectionName: "DataProtection")
            .WithReference(
                infrastructure.InvitationProtection,
                connectionName: "InvitationProtection"
            )
            .WithEnvironment("Runtime__OperatorPassword", infrastructure.OperatorPassword)
            .WithEnvironment("Runtime__CustomerPassword", infrastructure.RuntimePassword)
            .WithEnvironment("Runtime__AccessWorkerPassword", infrastructure.WorkerPassword)
            .WaitFor(infrastructure.Database)
            .WaitFor(infrastructure.DataProtection)
            .WaitFor(infrastructure.InvitationProtection);
    }

    internal static void ConfigureServer(
        IResourceBuilder<ProjectResource> server,
        IResourceBuilder<ProjectResource> migrator,
        DataResources infrastructure,
        AppHostProfile profile
    )
    {
        server
            .WithReference(infrastructure.RuntimeConnection, connectionName: "Customer")
            .WithReference(infrastructure.DataProtection, connectionName: "DataProtection")
            .WithReference(
                infrastructure.InvitationProtection,
                connectionName: "InvitationProtection"
            )
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
            .WithEnvironment(
                "BrowserReview__Environment",
                profile == AppHostProfile.EndToEnd ? "e2e" : "local"
            )
            .WithHttpEndpoint(port: profile.ServerHttpPort, name: "http")
            .WithHttpsEndpoint(port: profile.ServerHttpsPort, name: "https")
            .WithHttpHealthCheck("/health")
            .WaitForCompletion(migrator);
    }

    internal static IResourceBuilder<ViteAppResource> AddOrganizationPortal(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server,
        AppHostProfile profile
    ) =>
        AddPortal(
            builder,
            server,
            "organization-portal",
            "apps/organization",
            profile.OrganizationPortalHttpsPort
        );

    internal static IResourceBuilder<ViteAppResource> AddPersonnelPortal(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server,
        AppHostProfile profile
    ) =>
        AddPortal(
            builder,
            server,
            "personnel-portal",
            "apps/personnel",
            profile.PersonnelPortalHttpsPort
        );

    internal static IResourceBuilder<ViteAppResource> AddHiringPortal(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server,
        AppHostProfile profile
    ) => AddPortal(builder, server, "hiring-portal", "apps/hiring", profile.HiringPortalHttpsPort);

    internal static IResourceBuilder<ViteAppResource> AddGrowthPortal(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server,
        AppHostProfile profile
    ) => AddPortal(builder, server, "growth-portal", "apps/growth", profile.GrowthPortalHttpsPort);

    internal static IResourceBuilder<ViteAppResource> AddPortal(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server,
        string name,
        string directory,
        int? port
    ) =>
        AddFrontend(builder, name, directory, port)
            .WithEnvironment("API_HTTPS", server.GetEndpoint("https"))
            .WaitFor(server);

    internal static IResourceBuilder<ViteAppResource> AddHelpPortal(
        IDistributedApplicationBuilder builder,
        AppHostProfile profile
    ) => AddFrontend(builder, "help-portal", "apps/help", profile.HelpPortalHttpsPort);

    private static IResourceBuilder<ViteAppResource> AddFrontend(
        IDistributedApplicationBuilder builder,
        string name,
        string directory,
        int? port
    )
    {
        var repository = Path.GetFullPath("../..", builder.AppHostDirectory);
#pragma warning disable ASPIRECERTIFICATES001 // Aspire manages the local Vite HTTPS certificate.
        return builder
            .AddViteApp(name, Path.Combine(repository, directory))
            .WithPnpm(install: false)
            // AddViteApp owns one endpoint. Certificate wiring upgrades its scheme to HTTPS.
            .WithEndpoint("http", endpoint => endpoint.Port = port)
            .WithHttpsDeveloperCertificate()
            .WithDeveloperCertificateTrust(true)
            .WithHttpHealthCheck("/", endpointName: "http");
#pragma warning restore ASPIRECERTIFICATES001
    }
}
