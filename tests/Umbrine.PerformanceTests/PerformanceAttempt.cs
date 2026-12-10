using System.Text.Json;
using System.Text.Json.Nodes;
using Umbrine.Testing;

namespace Umbrine.PerformanceTests;

internal sealed class PerformanceAttempt(string id, HostedTestRun run)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly DateTimeOffset startedAt = DateTimeOffset.UtcNow;

    public string Id => id;
    public string Reports => run.Reports;
    public string PrivateDirectory => run.PrivateDirectory;
    public string Stage { get; set; } = "startup";

    public static async Task RunAsync(
        string repository,
        ITestOutputHelper output,
        Func<PerformanceAttempt, Task> runHostedAsync
    )
    {
        var id = Guid.NewGuid().ToString("N");
        var run = new HostedTestRun(repository, "k6", "performance", id);
        var attempt = new PerformanceAttempt(id, run);
        var started = false;
        try
        {
            using (run)
            {
                output.WriteLine($"k6 reports: {attempt.Reports}");
                await attempt.WriteJsonAsync(
                    "host-outcome.json",
                    attempt.GetOutcome("incomplete"),
                    overwrite: false
                );
                started = true;
                await attempt.WriteJsonAsync("metadata.json", attempt.InitialMetadata());
                await runHostedAsync(attempt);
            }

            await attempt.CompleteAsync("passed");
        }
        catch when (started)
        {
            try
            {
                await attempt.CompleteAsync("failed");
            }
            catch (Exception exception)
            {
                output.WriteLine($"Could not finalize performance evidence: {exception.Message}");
            }

            throw;
        }
    }

    private JsonObject InitialMetadata() =>
        new()
        {
            ["schemaVersion"] = 1,
            ["runId"] = Id,
            ["startedAt"] = startedAt,
            ["stage"] = Stage,
            ["status"] = "incomplete",
        };

    private async Task CompleteAsync(string status)
    {
        var outcome = GetOutcome(status);
        if (!outcome.Passed)
            await WriteJsonAsync("host-outcome.json", outcome);

        var path = Path.Combine(Reports, "metadata.json");
        var metadata = File.Exists(path)
            ? JsonNode.Parse(await File.ReadAllTextAsync(path)) as JsonObject
            : null;
        metadata ??= InitialMetadata();
        if (outcome.Passed || metadata["status"]?.GetValue<string>() != "failed")
            metadata["stage"] = outcome.Stage;

        metadata["status"] = status;
        metadata["completedAt"] = JsonValue.Create(outcome.CompletedAt);
        metadata["host"] = JsonSerializer.SerializeToNode(outcome, Json);
        await WriteJsonAsync("metadata.json", metadata);
        if (outcome.Passed)
            await WriteJsonAsync("host-outcome.json", outcome);
    }

    private Outcome GetOutcome(string status) =>
        new(
            Id,
            status,
            status == "passed",
            status == "passed" ? "completed" : Stage,
            startedAt,
            status == "incomplete" ? null : DateTimeOffset.UtcNow
        );

    private async Task WriteJsonAsync<T>(string name, T value, bool overwrite = true)
    {
        var path = Path.Combine(Reports, name);
        var pending = path + ".host.tmp";
        await File.WriteAllTextAsync(pending, JsonSerializer.Serialize(value, Json));
        File.Move(pending, path, overwrite);
    }

    private sealed record Outcome(
        string RunId,
        string Status,
        bool Passed,
        string Stage,
        DateTimeOffset StartedAt,
        DateTimeOffset? CompletedAt
    );
}
