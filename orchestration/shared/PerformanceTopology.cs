using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;

namespace Umbrine.Orchestration;

/// <summary>Disposable backend-only topology for the bounded HTTP performance baseline.</summary>
public static class PerformanceTopology
{
    public const string K6ImageTag = "1.6.0";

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
        var identity = builder
            .AddKeycloak(
                "identity",
                adminPassword: Infrastructure.AddSecret(
                    builder,
                    "keycloak-password",
                    AppHostProfile.EndToEnd
                )
            )
            .WithImageTag("26.8.0")
            .WithRealmImport(
                Path.GetFullPath("../e2e/Keycloak/umbrine-realm.json", builder.AppHostDirectory)
            )
            .WithHttpHealthCheck(
                "/realms/umbrine/.well-known/openid-configuration",
                endpointName: "http"
            )
            .WithEnvironment("UMBRINE_CLIENT_SECRET", secret);
        // The same disposable realm supports direct backend login here; no Vite proxy is involved.
        foreach (var prefix in new[] { "UMBRINE", "UMBRINE_PERSONNEL", "UMBRINE_HIRING" })
        {
            identity.WithEnvironment(
                $"{prefix}_CALLBACK",
                ReferenceExpression.Create($"{endpoint}/signin-oidc")
            );
            identity.WithEnvironment(
                $"{prefix}_LOGOUT_CALLBACK",
                ReferenceExpression.Create($"{endpoint}/signout-callback-oidc")
            );
        }

        server
            .WithEnvironment(
                "Oidc__Authority",
                ReferenceExpression.Create($"{identity.GetEndpoint("http")}/realms/umbrine")
            )
            .WithEnvironment("Oidc__ClientId", "umbrine-customer")
            .WithEnvironment("Oidc__TrustLocalEmail", "true")
            .WithEnvironment("Oidc__ClientSecret", secret)
            .WaitFor(identity);

        var repository = Path.GetFullPath("../..", builder.AppHostDirectory);
        var artifacts = Path.Combine(repository, ".artifacts", "performance", runId);
        Directory.CreateDirectory(artifacts);
        var liveDashboard = builder.Configuration.GetValue<bool>("Performance:LiveDashboard");
        var prepare = AddHarness("performance-prepare", "prepare");
        AddHarness("performance-verify", "verify");
        var warmup = AddLoad("k6-warmup", "warmup").WaitForCompletion(prepare);
        AddLoad("k6-measured", "measured").WaitForCompletion(warmup);

        IResourceBuilder<ExecutableResource> AddHarness(string name, string stage)
        {
            var resource = builder
                .AddExecutable(name, "node", repository, $"eng/performance/{stage}.mjs")
                .WithEnvironment("UMBRINE_PERFORMANCE_ORIGIN", endpoint)
                .WithEnvironment(
                    "UMBRINE_PERFORMANCE_IDENTITY",
                    identity.GetEndpoint("http", KnownNetworkIdentifiers.LocalhostNetwork)
                )
                .WithEnvironment("UMBRINE_PERFORMANCE_RUN_ID", runId)
                .WithEnvironment("UMBRINE_PERFORMANCE_K6_VERSION", K6ImageTag)
                .WithExplicitStart()
                .WaitFor(server)
                .ExcludeFromManifest();
            foreach (var setting in new[] { "Workflows", "Profile", "Dataset" })
            {
                if (builder.Configuration[$"Performance:{setting}"] is { Length: > 0 } value)
                    resource.WithEnvironment(
                        $"UMBRINE_PERFORMANCE_{setting.ToUpperInvariant()}",
                        value
                    );
            }

            return resource;
        }

        IResourceBuilder<K6Resource> AddLoad(string name, string phase)
        {
            var resource = builder
                .AddK6(name)
                .WithImageTag(K6ImageTag)
                .WithScript("/scripts/workload.js")
                .WithBindMount(
                    Path.Combine(repository, "eng", "performance"),
                    "/scripts",
                    isReadOnly: true
                )
                .WithBindMount(artifacts, "/reports")
                // Root in this unprivileged/rootless test container can read the host user's 0600 fixture.
                .WithContainerRuntimeArgs(
                    "--user",
                    "0",
                    "--cpus",
                    "2",
                    "--memory",
                    "512m",
                    "--memory-swap",
                    "512m",
                    "--pids-limit",
                    "128"
                )
                .WithEnvironment("GOMAXPROCS", "2")
                .WithEnvironment("K6_NO_USAGE_REPORT", "true")
                .WithEnvironment("K6_WEB_DASHBOARD", "true")
                .WithEnvironment("K6_WEB_DASHBOARD_PORT", liveDashboard ? "5665" : "-1")
                .WithEnvironment("K6_WEB_DASHBOARD_OPEN", "false")
                .WithEnvironment("K6_WEB_DASHBOARD_PERIOD", "1s")
                .WithEnvironment("K6_WEB_DASHBOARD_EXPORT", $"/reports/{phase}.html")
                .WithEnvironment("UMBRINE_PERFORMANCE_FIXTURE", "/reports/private/fixture.json")
                .WithEnvironment("UMBRINE_PERFORMANCE_SUMMARY", $"/reports/{phase}.json")
                .WithEnvironment("UMBRINE_PERFORMANCE_PHASE", phase)
                // Native endpoint translation reaches the host API from the container network.
                .WithEnvironment(
                    "UMBRINE_PERFORMANCE_ORIGIN",
                    server.GetEndpoint(
                        "https",
                        KnownNetworkIdentifiers.DefaultAspireContainerNetwork
                    )
                )
                .WithReference(server)
                .WithExplicitStart()
                .WaitFor(server)
                .ExcludeFromManifest();
            if (liveDashboard)
                resource
                    .WithEnvironment("K6_WEB_DASHBOARD_HOST", "0.0.0.0")
                    .WithHttpEndpoint(name: "dashboard", targetPort: 5665);

            return resource;
        }
    }
}
