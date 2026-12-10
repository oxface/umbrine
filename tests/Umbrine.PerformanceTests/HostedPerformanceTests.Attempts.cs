using System.Text.Json;

namespace Umbrine.PerformanceTests;

public sealed partial class HostedPerformanceTests
{
    [Fact]
    public async Task PerformanceAppHost_RepeatedRunIdWithStartupFailure_RecordsOnlyNewEvidence()
    {
        const string groupVariable = "UMBRINE_TEST_RUN_ID";
        const string certificateVariable = "UMBRINE_HTTPS_CERTIFICATE";
        var previousGroup = Environment.GetEnvironmentVariable(groupVariable);
        var previousCertificate = Environment.GetEnvironmentVariable(certificateVariable);
        var group = Guid.NewGuid().ToString("N");
        var cancellationToken = TestContext.Current.CancellationToken;
        var root = FindRepository();
        var reports = Path.Combine(root, ".artifacts", "test-runs", group, "performance", "k6");
        var prior = Directory.CreateDirectory(Path.Combine(reports, Guid.NewGuid().ToString("N")));
        const string passed = "{\"status\":\"passed\"}";
        await File.WriteAllTextAsync(
            Path.Combine(prior.FullName, "metadata.json"),
            passed,
            cancellationToken
        );
        await File.WriteAllTextAsync(
            Path.Combine(prior.FullName, "api-process.jsonl"),
            "old samples",
            cancellationToken
        );
        try
        {
            Environment.SetEnvironmentVariable(groupVariable, group);
            Environment.SetEnvironmentVariable(certificateVariable, null);
            var failure = await Record.ExceptionAsync(
                PerformanceAppHost_BoundedHttpWorkload_PersistsSuccessfulOperations
            );
            if (OperatingSystem.IsLinux())
                Assert.Contains(
                    "certificate trust",
                    Assert.IsType<InvalidOperationException>(failure).Message
                );
            else
                Assert.IsType<PlatformNotSupportedException>(failure);

            var attempt = Assert.Single(Directory.GetDirectories(reports), path =>
                path != prior.FullName
            );
            using var metadata = JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    Path.Combine(attempt, "metadata.json"),
                    cancellationToken
                )
            );
            Assert.Equal(
                Path.GetFileName(attempt),
                metadata.RootElement.GetProperty("runId").GetString()
            );
            Assert.Equal("failed", metadata.RootElement.GetProperty("status").GetString());
            Assert.Equal("startup", metadata.RootElement.GetProperty("stage").GetString());
            using var outcome = JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    Path.Combine(attempt, "host-outcome.json"),
                    cancellationToken
                )
            );
            Assert.False(outcome.RootElement.GetProperty("passed").GetBoolean());
            Assert.False(File.Exists(Path.Combine(attempt, "api-process.jsonl")));
            Assert.False(File.Exists(Path.Combine(attempt, "measured.html")));
            Assert.Equal(
                passed,
                await File.ReadAllTextAsync(
                    Path.Combine(prior.FullName, "metadata.json"),
                    cancellationToken
                )
            );
            Assert.Equal(
                "old samples",
                await File.ReadAllTextAsync(
                    Path.Combine(prior.FullName, "api-process.jsonl"),
                    cancellationToken
                )
            );
        }
        finally
        {
            Environment.SetEnvironmentVariable(groupVariable, previousGroup);
            Environment.SetEnvironmentVariable(certificateVariable, previousCertificate);
            Directory.Delete(Path.Combine(root, ".artifacts", "test-runs", group), recursive: true);
        }
    }
}
