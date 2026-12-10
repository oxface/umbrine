using System.Diagnostics;
using System.Text.Json;

namespace Umbrine.PerformanceTests;

internal static class PerformanceProcessSampler
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static async Task CaptureAsync(
        int pid,
        string directory,
        CancellationToken cancellationToken
    )
    {
        using var process = Process.GetProcessById(pid);
        await using var log = new StreamWriter(
            new FileStream(Path.Combine(directory, "api-process.jsonl"), FileMode.CreateNew)
        );
        var samples = new List<Sample>();
        var started = DateTimeOffset.UtcNow;
        try
        {
            while (true)
            {
                await CaptureSampleAsync();
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await CaptureSampleAsync();
        }
        finally
        {
            if (samples.Count > 0)
            {
                var first = samples[0];
                var last = samples[^1];
                await File.WriteAllTextAsync(
                    Path.Combine(directory, "api-process-summary.json"),
                    JsonSerializer.Serialize(
                        new
                        {
                            pid,
                            measuredSeconds = (last.At - first.At) / 1000d,
                            firstRssMiB = first.RssKiB / 1024d,
                            lastRssMiB = last.RssKiB / 1024d,
                            peakRssMiB = samples.Max(sample => sample.RssKiB) / 1024d,
                            cpuSeconds = last.CpuSeconds - first.CpuSeconds,
                            note = "API process only; RSS is not managed heap. Shared-VM measurements are not capacity or leak proof.",
                        },
                        Json
                    ),
                    CancellationToken.None
                );
            }
        }

        async Task CaptureSampleAsync()
        {
            process.Refresh();
            var now = DateTimeOffset.UtcNow;
            var sample = new Sample(
                now.ToUnixTimeMilliseconds(),
                (long)(now - started).TotalMilliseconds,
                process.WorkingSet64 / 1024,
                process.TotalProcessorTime.TotalSeconds,
                process.Threads.Count
            );
            samples.Add(sample);
            await log.WriteLineAsync(JsonSerializer.Serialize(sample, Json));
            await log.FlushAsync(CancellationToken.None);
        }
    }

    private sealed record Sample(
        long At,
        long ElapsedMs,
        long RssKiB,
        double CpuSeconds,
        int Threads
    );
}
