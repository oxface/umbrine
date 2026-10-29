using System.Globalization;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.DependencyInjection;

namespace Umbrine.AppHostTests;

internal static class FiniteResource
{
    public static async Task RunAsync(
        DistributedApplication app,
        string name,
        ITestOutputHelper output,
        CancellationToken cancellationToken
    )
    {
        using var logCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken
        );
        var logger = app.Services.GetRequiredService<ResourceLoggerService>();
        var logs = Task.CompletedTask;
        try
        {
            var completion = app.ResourceNotifications.WaitForResourceAsync(
                name,
                resource =>
                    resource.Snapshot.ExitCode.HasValue
                    || resource.Snapshot.State?.Text == KnownResourceStates.FailedToStart,
                cancellationToken
            );
            var started = await app.ResourceCommands.ExecuteCommandAsync(
                name,
                KnownResourceCommands.StartCommand,
                cancellationToken
            );
            Assert.True(started.Success, $"Resource '{name}' could not start.");
            var running = await app.ResourceNotifications.WaitForResourceAsync(
                name,
                resource =>
                    resource.Snapshot.StartTimeStamp.HasValue
                    || resource.Snapshot.ExitCode.HasValue
                    || resource.Snapshot.State?.Text == KnownResourceStates.FailedToStart,
                cancellationToken
            );
            logs = ForwardLogsAsync(logger, running.ResourceId, output, logCancellation.Token);
            var finished = await completion;

            Assert.True(
                finished.Snapshot.ExitCode == 0,
                $"Resource '{name}' ended in {finished.Snapshot.State?.Text} with exit code {finished.Snapshot.ExitCode?.ToString(CultureInfo.InvariantCulture) ?? "missing"}. Inspect its captured output and artifacts."
            );
        }
        finally
        {
            await logCancellation.CancelAsync();
            await logs;
        }
    }

    private static async Task ForwardLogsAsync(
        ResourceLoggerService logger,
        string name,
        ITestOutputHelper output,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Use the runtime instance ID and its native log backlog, never environment snapshots.
            await foreach (var batch in logger.WatchAsync(name).WithCancellation(cancellationToken))
            foreach (var line in batch)
                output.WriteLine(line.Content);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }
}
