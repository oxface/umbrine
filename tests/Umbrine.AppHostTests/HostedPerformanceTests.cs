using System.Runtime.ExceptionServices;
using System.Text.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.Configuration;

namespace Umbrine.AppHostTests;

public sealed class HostedPerformanceTests(ITestOutputHelper output)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact(Explicit = true)]
    public async Task PerformanceAppHost_BoundedHttpWorkload_PersistsSuccessfulOperations()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        timeout.CancelAfter(TimeSpan.FromMinutes(20));
        var token = timeout.Token;
        var runId = Guid.NewGuid().ToString("N");
        await using var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Umbrine_Performance_AppHost>(
                ["--environment=Development", $"--Performance:RunId={runId}"],
                token
            );
        var directory = Path.GetFullPath(
            $"../../.artifacts/performance/{runId}",
            builder.AppHostDirectory
        );
        await using var app = await builder.BuildAsync(token);
        using var startup = CancellationTokenSource.CreateLinkedTokenSource(token);
        startup.CancelAfter(TimeSpan.FromMinutes(3));
        await app.StartAsync(startup.Token);
        await app.ResourceNotifications.WaitForResourceHealthyAsync("server", startup.Token);

        ExceptionDispatchInfo? failure = null;
        try
        {
            await FiniteResource.RunAsync(app, "performance-prepare", output, token);
            await RunLoadAsync("k6-warmup", "warmup");
            using var metadata = JsonDocument.Parse(
                await File.ReadAllTextAsync(Path.Combine(directory, "metadata.json"), token)
            );
            var pid = metadata.RootElement.GetProperty("apiPid").GetInt32();
            using var sampling = CancellationTokenSource.CreateLinkedTokenSource(token);
            var samples = PerformanceProcessSampler.CaptureAsync(pid, directory, sampling.Token);
            try
            {
                await RunLoadAsync("k6-measured", "measured");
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
            // Finalization runs even after a failed load, and never substitutes a passing report.
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            try
            {
                await File.WriteAllTextAsync(
                    Path.Combine(directory, "host-outcome.json"),
                    JsonSerializer.Serialize(new { passed = failure is null }, Json),
                    cleanup.Token
                );
                await FiniteResource.RunAsync(app, "performance-verify", output, cleanup.Token);
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                var privateDirectory = Path.Combine(directory, "private");
                if (Directory.Exists(privateDirectory))
                    Directory.Delete(privateDirectory, recursive: true);
            }
        }

        failure?.Throw();
        return;

        async Task RunLoadAsync(string resourceName, string phase)
        {
            try
            {
                if (builder.Configuration.GetValue<bool>("Performance:LiveDashboard"))
                {
                    var url = app.GetEndpoint(resourceName, "dashboard");
                    await File.WriteAllTextAsync(
                        Path.Combine(directory, $"{phase}-dashboard.json"),
                        JsonSerializer.Serialize(new { url }, Json),
                        token
                    );
                    output.WriteLine(
                        $"Native k6 live dashboard ({phase}): {url}. Close the dashboard browser tab after load to allow k6 to exit."
                    );
                }

                await FiniteResource.RunAsync(
                    app,
                    resourceName,
                    output,
                    token,
                    Path.Combine(directory, $"{phase}.log")
                );
            }
            finally
            {
                using var capture = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                int? code = null;
                string? state = null;
                try
                {
                    var terminal = await app.ResourceNotifications.WaitForResourceAsync(
                        resourceName,
                        resource =>
                            resource.Snapshot.ExitCode.HasValue
                            || resource.Snapshot.State?.Text == KnownResourceStates.FailedToStart,
                        capture.Token
                    );
                    code = terminal.Snapshot.ExitCode;
                    state = terminal.Snapshot.State?.Text;
                }
                catch (OperationCanceledException) when (capture.IsCancellationRequested)
                {
                    state = "Incomplete";
                }

                await File.WriteAllTextAsync(
                    Path.Combine(directory, $"{phase}-outcome.json"),
                    JsonSerializer.Serialize(new { code, state }, Json)
                );
            }
        }
    }
}
