using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Umbrine.Access.Contracts;

namespace Umbrine.IntegrationTests;

/// <summary>
/// Wraps the host's notification audience so a test controls the email target one recipient
/// resolves on each lookup, and every other recipient resolves to no target.
/// </summary>
internal sealed class ShiftingNotificationAudience(
    INotificationAudience inner,
    Guid organizationId,
    Guid userId,
    Func<int, NotificationEmailTarget?> target,
    ShiftingNotificationAudience.Counter lookups
) : INotificationAudience
{
    internal sealed class Counter
    {
        private int value;

        internal int Value => Volatile.Read(ref value);

        internal int Next() => Interlocked.Increment(ref value);
    }

    public Task RecordVerifiedEmailAsync(
        Guid user,
        string? verifiedEmail,
        CancellationToken cancellationToken
    ) => inner.RecordVerifiedEmailAsync(user, verifiedEmail, cancellationToken);

    public Task<IReadOnlyList<NotificationOrganization>> ListOrganizationsAsync(
        Guid afterId,
        int limit,
        CancellationToken cancellationToken
    ) => inner.ListOrganizationsAsync(afterId, limit, cancellationToken);

    public Task<IReadOnlyList<NotificationRecipient>> ListRecipientsAsync(
        Guid organization,
        Guid afterUserId,
        int limit,
        CancellationToken cancellationToken
    ) => inner.ListRecipientsAsync(organization, afterUserId, limit, cancellationToken);

    public Task<NotificationEmailTarget?> FindEmailTargetAsync(
        Guid organization,
        Guid user,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult(
            organization == organizationId && user == userId ? target(lookups.Next()) : null
        );
}

/// <summary>A minimal SMTP server that accepts every message and records its recipients.</summary>
internal sealed partial class RecordingSmtpServer : IAsyncDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stop = new();
    private readonly Task accepting;
    private readonly List<string> recipients = [];

    internal RecordingSmtpServer()
    {
        listener.Start();
        accepting = Task.Run(AcceptAsync);
    }

    internal int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    internal IReadOnlyList<string> Recipients
    {
        get
        {
            lock (recipients)
                return [.. recipients];
        }
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        listener.Stop();
        try
        {
            await accepting;
        }
        catch (Exception error) when (error is OperationCanceledException or SocketException)
        {
            // The listener was stopped.
        }

        stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!stop.IsCancellationRequested)
        {
            var client = await listener.AcceptTcpClientAsync(stop.Token);
            _ = Task.Run(() => ServeAsync(client));
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using var connection = client;
        try
        {
            await using var stream = connection.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            await using var writer = new StreamWriter(stream, new UTF8Encoding(false))
            {
                NewLine = "\r\n",
                AutoFlush = true,
            };
            await writer.WriteLineAsync("220 test ESMTP");
            while (await reader.ReadLineAsync(stop.Token) is { } line)
            {
                var command = line.ToUpperInvariant();
                if (command.StartsWith("EHLO", StringComparison.Ordinal))
                    await writer.WriteLineAsync("250 test");
                else if (command.StartsWith("RCPT TO:", StringComparison.Ordinal))
                {
                    lock (recipients)
                        recipients.Add(RecipientAddress().Match(line).Groups[1].Value);

                    await writer.WriteLineAsync("250 OK");
                }
                else if (command.StartsWith("DATA", StringComparison.Ordinal))
                {
                    await writer.WriteLineAsync("354 Go ahead");
                    while (await reader.ReadLineAsync(stop.Token) is { } body && body != ".") { }

                    await writer.WriteLineAsync("250 OK");
                }
                else if (command.StartsWith("QUIT", StringComparison.Ordinal))
                {
                    await writer.WriteLineAsync("221 Bye");
                    return;
                }
                else
                    await writer.WriteLineAsync("250 OK");
            }
        }
        catch (Exception error)
            when (error is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The client or the test host went away.
        }
    }

    [GeneratedRegex("<([^>]*)>")]
    private static partial Regex RecipientAddress();
}

/// <summary>Collects warnings and errors a test host logs so a failed assertion can show them.</summary>
internal sealed class CapturedLogs : ILoggerProvider
{
    private readonly List<string> lines = [];

    internal string Text
    {
        get
        {
            lock (lines)
                return string.Join(Environment.NewLine, lines);
        }
    }

    public ILogger CreateLogger(string categoryName) => new Capture(categoryName, lines);

    public void Dispose() { }

    private sealed class Capture(string category, List<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            if (!IsEnabled(logLevel))
                return;

            lock (lines)
                lines.Add(
                    $"{logLevel} {category}: {formatter(state, exception)} {exception?.GetType().Name}"
                );
        }
    }
}
