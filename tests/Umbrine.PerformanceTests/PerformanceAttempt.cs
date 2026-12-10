using System.Text.Json;
using System.Text.Json.Nodes;
using Umbrine.Testing;

namespace Umbrine.PerformanceTests;

internal sealed class PerformanceAttempt(string id, HostedTestRun run, DateTimeOffset startedAt)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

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
        var reservedId = Environment.GetEnvironmentVariable("UMBRINE_K6_ATTEMPT_ID");
        if (
            reservedId is not null
            && (
                !Guid.TryParseExact(reservedId, "N", out var parsed)
                || parsed.ToString("N") != reservedId
            )
        )
            throw new InvalidOperationException(
                "UMBRINE_K6_ATTEMPT_ID must be a lowercase GUID without hyphens."
            );

        var id = reservedId ?? Guid.NewGuid().ToString("N");
        var run = new HostedTestRun(repository, "k6", "performance", id);
        var startedAt = reservedId is null
            ? DateTimeOffset.UtcNow
            : await ReadReservationAsync(id, run.Reports);
        var attempt = new PerformanceAttempt(id, run, startedAt);
        var started = false;
        try
        {
            using (run)
            {
                output.WriteLine($"k6 reports: {attempt.Reports}");
                if (reservedId is null)
                    await attempt.WriteJsonAsync(
                        "host-outcome.json",
                        attempt.GetOutcome("incomplete"),
                        overwrite: false
                    );

                // Only one hosted test can claim the launcher's reservation.
                await attempt.WriteJsonAsync(
                    "metadata.json",
                    attempt.InitialMetadata(),
                    overwrite: false
                );
                started = true;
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

    private static async Task<DateTimeOffset> ReadReservationAsync(string id, string reports)
    {
        var json = await File.ReadAllTextAsync(Path.Combine(reports, "host-outcome.json"));
        var outcome = JsonSerializer.Deserialize<Outcome>(json, Json);
        if (
            outcome
                is not { Status: "incomplete", Passed: false, Stage: "startup", CompletedAt: null }
            || outcome.RunId != id
            || outcome.StartedAt == default
        )
            throw new InvalidOperationException($"No open k6 startup reservation for {id}.");

        return outcome.StartedAt;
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
        var pending = $"{path}.{Guid.NewGuid():N}.host.tmp";
        try
        {
            await File.WriteAllTextAsync(pending, JsonSerializer.Serialize(value, Json));
            File.Move(pending, path, overwrite);
        }
        finally
        {
            File.Delete(pending);
        }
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
