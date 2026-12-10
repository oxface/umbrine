using System.Net;
using System.Net.Sockets;
using Npgsql;

namespace Umbrine.IntegrationTests;

public sealed class FoundationStartupTests
{
    [Fact]
    public async Task Migrator_StalledPostgresConnection_TimesOutAndClosesConnection()
    {
        using var guard = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        guard.CancelAfter(TimeSpan.FromSeconds(15));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = IPAddress.Loopback.ToString(),
            Port = ((IPEndPoint)listener.LocalEndpoint).Port,
            Username = "migration-test",
            Database = "migration-test",
            SslMode = SslMode.Disable,
            Timeout = 60,
        };
        var migration = FoundationFixture.RunMigratorAsync(
            connection.ConnectionString,
            timeout: TimeSpan.FromSeconds(5)
        );
        try
        {
            using var peer = await listener.AcceptTcpClientAsync(guard.Token);
            var stream = peer.GetStream();
            await stream.ReadExactlyAsync(new byte[1], guard.Token);
            var exception = await Assert.ThrowsAsync<TimeoutException>(() =>
                migration.WaitAsync(guard.Token)
            );
            Assert.Contains("migrator", exception.Message, StringComparison.OrdinalIgnoreCase);
            await stream.CopyToAsync(Stream.Null, guard.Token);
        }
        finally
        {
            listener.Stop();
            // Wait for the child to finish even if an assertion failed and the peer was closed.
            await Record.ExceptionAsync(() =>
                migration.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)
            );
        }
    }
}
