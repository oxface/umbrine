using System.Diagnostics;

namespace Umbrine.Testing;

internal static class NativeTestProcess
{
    public static ProcessStartInfo Command(
        string executable,
        string directory,
        params string[] args
    )
    {
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
        };
        foreach (var argument in args)
            start.ArgumentList.Add(argument);

        return start;
    }

    public static async Task<int> RunAsync(
        ProcessStartInfo start,
        CancellationToken cancellationToken,
        string? logFile = null
    )
    {
        start.RedirectStandardOutput = logFile is not null;
        start.RedirectStandardError = logFile is not null;
        cancellationToken.ThrowIfCancellationRequested();
        await using var log = logFile is null ? null : File.CreateText(logFile);
        using var process =
            Process.Start(start)
            ?? throw new InvalidOperationException($"Could not start {start.FileName}.");
        var stdout = log is null
            ? Task.CompletedTask
            : CopyAsync(process.StandardOutput, Console.Out);
        var stderr = log is null
            ? Task.CompletedTask
            : CopyAsync(process.StandardError, Console.Error);
        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }

            await Task.WhenAll(stdout, stderr);
        }

        return process.ExitCode;

        async Task CopyAsync(StreamReader source, TextWriter destination)
        {
            while (await source.ReadLineAsync(CancellationToken.None) is { } line)
            {
                await destination.WriteLineAsync(line);
                lock (log!)
                {
                    log!.WriteLine(line);
                    log.Flush();
                }
            }
        }
    }
}
