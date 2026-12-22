using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

namespace Umbrine.Orchestration;

/// <summary>Disposable backend-only topology for the bounded HTTP performance baseline.</summary>
public static class PerformanceTopology
{
    public static void Configure(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<ProjectResource> server,
        IResourceBuilder<ProjectResource> migrator
    )
    {
        var infrastructure = Infrastructure.Add(builder, new(false, "umbrine_performance"));
        CustomerApplications.ConfigureMigrator(migrator, infrastructure);
        CustomerApplications.ConfigureServer(
            server,
            migrator,
            infrastructure,
            AppHostProfile.EndToEnd
        );
        var runId = builder.Configuration["Performance:RunId"] ?? Guid.NewGuid().ToString("N");
        if (!Guid.TryParseExact(runId, "N", out _))
            throw new ArgumentException("Performance:RunId must be an N-format GUID.");
        server
            .WithEnvironment("Inference__DeterministicTestClient", "true")
            .WithEnvironment("UMBRINE_PERFORMANCE_RUN_ID", runId);

        var endpoint = server.GetEndpoint("https", KnownNetworkIdentifiers.LocalhostNetwork);
        var secret = Infrastructure.AddSecret(
            builder,
            "oidc-client-secret",
            AppHostProfile.EndToEnd
        );
        var identity = Identity
            .AddKeycloak(builder, AppHostProfile.EndToEnd)
            .WithRealmImport(
                Path.GetFullPath("../e2e/Keycloak/umbrine-realm.json", builder.AppHostDirectory)
            );
        // All customer clients use the direct BFF callback in the API-only topology. The seeded
        // accounts are verified; the relay only completes the realm's verification-mail settings.
        Identity.ConfigureCustomerRealm(
            identity,
            server,
            secret,
            Mail.AddRelay(builder, AppHostProfile.EndToEnd),
            endpoint,
            endpoint,
            endpoint,
            endpoint,
            endpoint,
            endpoint
        );
    }
}
