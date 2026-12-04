using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.JavaScript;
using Aspire.Hosting.Testing;
using Umbrine.Testing;

namespace Umbrine.BrowserTests;

internal static class BrowserPortals
{
    internal static void Configure(
        IDistributedApplicationBuilder builder,
        string[] portals,
        string[] servedPortals,
        HostedTestRun run
    )
    {
        foreach (var portal in portals)
        {
            var resource = builder
                .CreateResourceBuilder<ViteAppResource>(portal + "-portal")
                .WithExplicitStart();
            if (!servedPortals.Contains(portal, StringComparer.Ordinal))
                continue;

            resource.WithRunScript("preview", ["--outDir", AssetDirectory(run, portal)]);
            if (portal != "help")
                resource.WithHttpHealthCheck(
                    "/api/development/browser-environment",
                    endpointName: "http"
                );
        }
    }

    internal static async Task BuildAsync(
        DistributedApplication app,
        string repository,
        string[] portals,
        string[] servedPortals,
        HostedTestRun run,
        ITestOutputHelper output,
        CancellationToken cancellationToken
    )
    {
        foreach (var portal in servedPortals)
        {
            output.WriteLine($"Building browser assets for {portal}.");
            var directory = Path.Combine(repository, "apps", portal);
            var start = NativeTestProcess.Command(
                "node",
                directory,
                Path.Combine(directory, "node_modules", "vite", "bin", "vite.js"),
                "build",
                "--mode",
                "e2e",
                "--outDir",
                AssetDirectory(run, portal)
            );
            // Aspire has allocated the browser-visible origins, including for unstarted portals.
            foreach (var target in portals)
                start.Environment[$"VITE_{target.ToUpperInvariant()}_ORIGIN"] = Origin(
                    app,
                    target + "-portal"
                );

            var log = Path.Combine(run.Reports, $"build-{portal}.log");
            var code = await NativeTestProcess.RunAsync(start, cancellationToken, log);
            Assert.True(
                code == 0,
                $"Browser asset build for {portal} exited with code {code}. See {log}."
            );
        }
    }

    internal static async Task StartAsync(
        DistributedApplication app,
        string[] servedPortals,
        CancellationToken cancellationToken
    )
    {
        await Task.WhenAll(
            servedPortals.Select(async portal =>
            {
                var resource = portal + "-portal";
                var result = await app.ResourceCommands.ExecuteCommandAsync(
                    resource,
                    KnownResourceCommands.StartCommand,
                    cancellationToken
                );
                Assert.True(
                    result.Success,
                    $"Could not start the {portal} browser asset server: {result.Message}"
                );
                await app.ResourceNotifications.WaitForResourceHealthyAsync(
                    resource,
                    WaitBehavior.StopOnResourceUnavailable,
                    cancellationToken
                );
            })
        );
    }

    internal static string Origin(DistributedApplication app, string resource) =>
        app.GetEndpoint(resource, "http").GetLeftPart(UriPartial.Authority);

    private static string AssetDirectory(HostedTestRun run, string portal) =>
        Path.Combine(run.PrivateDirectory, "assets", portal);
}
