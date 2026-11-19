using System.Runtime.ExceptionServices;
using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Testing;

namespace Umbrine.PerformanceTests;

public sealed class HostedPerformanceTests(ITestOutputHelper output)
{
    private const string K6Version = "1.6.0";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact(Explicit = true)]
    public async Task PerformanceAppHost_BoundedHttpWorkload_PersistsSuccessfulOperations()
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException(
                "The k6 container and process sampler require Linux."
            );

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        timeout.CancelAfter(TimeSpan.FromMinutes(20));
        var token = timeout.Token;
        var runId = Guid.NewGuid().ToString("N");
        var live = IsEnabled("Performance__LiveDashboard");
        var certificate =
            Environment.GetEnvironmentVariable("UMBRINE_HTTPS_CERTIFICATE")
            ?? throw new InvalidOperationException(
                "Run via pnpm perf:k6 to configure certificate trust."
            );
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_Performance_AppHost>(
                ["--environment=Development", $"--Performance:RunId={runId}"],
                (options, _) =>
                    options.DisableDashboard = !IsEnabled("Performance__AspireDashboard"),
                token
            );
        var repository = Path.GetFullPath("../..", builder.AppHostDirectory);
        using var run = new HostedTestRun(repository, "k6", "performance");
        output.WriteLine($"k6 reports: {run.Reports}");
        var server = builder.CreateResourceBuilder<ProjectResource>("server");
        AddLoad("warmup", false);
        AddLoad("measured", live);

        await using var app = await builder.BuildAsync(token);
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(token);
        startup.CancelAfter(TimeSpan.FromMinutes(3));
        await app.StartAsync(startup.Token);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("server", startup.Token);

        var origin = app.GetEndpoint("server", "https").GetLeftPart(UriPartial.Authority);
        var identity = app.GetEndpoint("identity", "http").GetLeftPart(UriPartial.Authority);
        ExceptionDispatchInfo? failure = null;
        try
        {
            await RunHarnessAsync("prepare", token);
            await RunLoadAsync("warmup");
            using var metadata = JsonDocument.Parse(
                await File.ReadAllTextAsync(Path.Combine(run.Reports, "metadata.json"), token)
            );
            var pid = metadata.RootElement.GetProperty("apiPid").GetInt32();
            using var sampling = CancellationTokenSource.CreateLinkedTokenSource(token);
            var samples = PerformanceProcessSampler.CaptureAsync(pid, run.Reports, sampling.Token);
            try
            {
                await RunLoadAsync("measured");
            }
            finally
            {
                await sampling.CancelAsync();
                await samples;
            }
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            try
            {
                await File.WriteAllTextAsync(
                    Path.Combine(run.Reports, "host-outcome.json"),
                    JsonSerializer.Serialize(new { passed = failure is null }, Json),
                    cleanup.Token
                );
                await RunHarnessAsync("verify", cleanup.Token);
            }
            catch (Exception exception)
            {
                if (failure is not null)
                    output.WriteLine($"Performance verification also failed: {exception.Message}");

                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
        return;

        async Task RunHarnessAsync(string stage, CancellationToken cancellationToken)
        {
            var start = NativeTestProcess.Command(
                "node",
                repository,
                $"eng/performance/{stage}.mjs"
            );
            start.Environment["UMBRINE_PERFORMANCE_ORIGIN"] = origin;
            start.Environment["UMBRINE_PERFORMANCE_IDENTITY"] = identity;
            start.Environment["UMBRINE_PERFORMANCE_RUN_ID"] = runId;
            start.Environment["UMBRINE_PERFORMANCE_REPORT_DIR"] = run.Reports;
            start.Environment["UMBRINE_PERFORMANCE_PRIVATE_DIR"] = run.PrivateDirectory;
            start.Environment["UMBRINE_PERFORMANCE_K6_VERSION"] = K6Version;
            foreach (var setting in new[] { "Workflows", "Profile", "Dataset" })
                start.Environment[$"UMBRINE_PERFORMANCE_{setting.ToUpperInvariant()}"] =
                    Environment.GetEnvironmentVariable($"Performance__{setting}");

            var code = await NativeTestProcess.RunAsync(
                start,
                cancellationToken,
                Path.Combine(run.Reports, $"{stage}.log")
            );
            Assert.True(code == 0, $"Performance {stage} exited with code {code}.");
        }

        void AddLoad(string phase, bool dashboard)
        {
            var resource = builder
                .AddK6($"k6-{phase}")
                .WithImageTag(K6Version)
                .WithBindMount(
                    Path.Combine(repository, "eng", "performance"),
                    "/scripts",
                    isReadOnly: true
                )
                .WithBindMount(run.Reports, "/reports")
                .WithBindMount(run.PrivateDirectory, "/fixture", isReadOnly: true)
                .WithBindMount(certificate, "/trust/localhost.pem", isReadOnly: true)
                .WithScript("/scripts/workload.js", virtualUsers: null, duration: null)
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
                .WithEnvironment("SSL_CERT_FILE", "/trust/localhost.pem")
                .WithEnvironment("GOMAXPROCS", "2")
                .WithEnvironment("K6_NO_USAGE_REPORT", "true")
                .WithEnvironment("K6_WEB_DASHBOARD", "true")
                .WithEnvironment("K6_WEB_DASHBOARD_HOST", "0.0.0.0")
                .WithEnvironment("K6_WEB_DASHBOARD_PORT", dashboard ? "5665" : "-1")
                .WithEnvironment("K6_WEB_DASHBOARD_OPEN", "false")
                .WithEnvironment("K6_WEB_DASHBOARD_PERIOD", "1s")
                .WithEnvironment("K6_WEB_DASHBOARD_EXPORT", $"/reports/{phase}.html")
                .WithEnvironment("UMBRINE_PERFORMANCE_FIXTURE", "/fixture/fixture.json")
                .WithEnvironment("UMBRINE_PERFORMANCE_SUMMARY", $"/reports/{phase}.json")
                .WithEnvironment("UMBRINE_PERFORMANCE_PHASE", phase)
                .WithEnvironment(
                    "UMBRINE_PERFORMANCE_ORIGIN",
                    server.GetEndpoint(
                        "https",
                        KnownNetworkIdentifiers.DefaultAspireContainerNetwork
                    )
                )
                .WaitFor(server)
                .WithExplicitStart()
                .ExcludeFromManifest();
            if (dashboard)
                resource.WithHttpEndpoint(name: "dashboard", targetPort: 5665);
        }

        async Task RunLoadAsync(string phase)
        {
            var resource = $"k6-{phase}";
            if (live && phase == "measured")
            {
                var url = app.GetEndpoint(resource, "dashboard");
                await File.WriteAllTextAsync(
                    Path.Combine(run.Reports, $"{phase}-dashboard.json"),
                    JsonSerializer.Serialize(new { url }, Json),
                    token
                );
                output.WriteLine($"Native k6 live dashboard ({phase}): {url}");
            }

            int? code = null;
            try
            {
                var started = await app.ResourceCommands.ExecuteCommandAsync(
                    resource,
                    KnownResourceCommands.StartCommand,
                    token
                );
                Assert.True(started.Success, started.Message);
                var finished = await app.ResourceNotifications.WaitForResourceAsync(
                    resource,
                    state =>
                        state.Snapshot.ExitCode.HasValue
                        || state.Snapshot.State?.Text == KnownResourceStates.FailedToStart,
                    token
                );
                code = finished.Snapshot.ExitCode;
                using var capture = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var logger = app.Services.GetRequiredService<ResourceLoggerService>();
                await using var log = File.CreateText(Path.Combine(run.Reports, $"{phase}.log"));
                await foreach (
                    var batch in logger
                        .GetAllAsync(finished.ResourceId)
                        .WithCancellation(capture.Token)
                )
                foreach (var line in batch)
                    await log.WriteLineAsync(line.Content);
            }
            finally
            {
                await File.WriteAllTextAsync(
                    Path.Combine(run.Reports, $"{phase}-outcome.json"),
                    JsonSerializer.Serialize(new { code }, Json),
                    CancellationToken.None
                );
            }

            Assert.True(
                code == 0,
                $"Native k6 {phase} exited with code {code}. See {run.Reports}."
            );
        }
    }

    private static bool IsEnabled(string name) =>
        bool.TryParse(Environment.GetEnvironmentVariable(name), out var enabled) && enabled;
}
