using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.Configuration;
using Umbrine.InferenceEvals;

namespace Umbrine.InferenceTests;

public sealed class SharedEvaluationRunnerTests
{
    [Fact]
    public async Task EvaluationRunner_IndependentSuite_ComparesFixturesWithoutHiringOrCredentials()
    {
        var directory = Path.Combine(Path.GetTempPath(), "umbrine-shared-eval-" + Guid.NewGuid());
        try
        {
            var suite = new AgentEvaluationSuite(
                "Greeting",
                "gpt-6.1-sol",
                new(),
                async (client, _, _, scenario, token) =>
                    (
                        await new ChatClientAgent(client, "Return a greeting.").RunAsync(
                            scenario.Item.Split().QueryMessages,
                            cancellationToken: token
                        )
                    ).AsChatResponse(),
                [
                    new(
                        "greeting",
                        new EvalItem("Say hello", "Hello"),
                        () => [new GreetingEvaluator()],
                        () => [],
                        []
                    ),
                ],
                ["suite:greeting"],
                0,
                "greeting-v1"
            );
            var settings = new EvaluationOptions
            {
                OutputDirectory = directory,
                Models = "gpt-6.1-terra,gpt-6.1-sol",
                BaselineModel = "gpt-6.1-terra",
            };
            Assert.Equal(
                0,
                await EvaluationRunner.RunSuiteAsync(
                    suite,
                    new ConfigurationBuilder().Build(),
                    settings,
                    TestContext.Current.CancellationToken
                )
            );
            var report = Directory
                .GetFiles(directory, "report.json", SearchOption.AllDirectories)
                .Single();
            Assert.Contains(
                "Greeting.greeting",
                await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken)
            );
            using var ledger = JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    Directory.GetFiles(directory, "run.json", SearchOption.AllDirectories).Single(),
                    TestContext.Current.CancellationToken
                )
            );
            Assert.Equal(0, ledger.RootElement.GetProperty("modelCalls").GetInt32());
            Assert.True(ledger.RootElement.GetProperty("passed").GetBoolean());
            Assert.Equal(
                "greeting-v1",
                ledger.RootElement.GetProperty("datasetVersion").GetString()
            );
            var comparison = Assert.Single(
                ledger.RootElement.GetProperty("comparisons").EnumerateArray()
            );
            Assert.Equal("gpt-6.1-terra", comparison.GetProperty("baselineTargetId").GetString());
            Assert.Equal("gpt-6.1-sol", comparison.GetProperty("targetId").GetString());
            Assert.Equal(
                0,
                comparison.GetProperty("numericDeltas").GetProperty("GreetingLength").GetDouble()
            );
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EvaluationRunner_FailureOrCancellation_WritesLedgerAndReturnsFailure(
        bool cancel
    )
    {
        var directory = Path.Combine(Path.GetTempPath(), "umbrine-eval-failure-" + Guid.NewGuid());
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        try
        {
            var suite = new AgentEvaluationSuite(
                "Failure",
                "gpt-6.1-sol",
                new(),
                (client, _, _, _, _) =>
                {
                    if (cancel)
                        stop.Cancel();
                    throw new InvalidOperationException(
                        "Private error must not leak into the ledger"
                    );
                },
                [
                    new(
                        "failure",
                        new EvalItem("Say hello", "Hello"),
                        () => [new GreetingEvaluator()],
                        () => [],
                        []
                    ),
                ],
                ["suite:failure"],
                0,
                "failure-v1"
            );
            Assert.Equal(
                1,
                await EvaluationRunner.RunSuiteAsync(
                    suite,
                    new ConfigurationBuilder().Build(),
                    new() { OutputDirectory = directory, Repetitions = 2 },
                    stop.Token
                )
            );
            var json = await File.ReadAllTextAsync(
                Directory.GetFiles(directory, "run.json", SearchOption.AllDirectories).Single(),
                TestContext.Current.CancellationToken
            );
            using var ledger = JsonDocument.Parse(json);
            var attempts = ledger.RootElement.GetProperty("attempts");
            Assert.Equal(2, attempts.GetArrayLength());
            foreach (var attempt in attempts.EnumerateArray())
            {
                Assert.False(attempt.GetProperty("outputAvailable").GetBoolean());
                Assert.Equal(cancel ? 4 : 3, attempt.GetProperty("status").GetInt32());
            }

            Assert.DoesNotContain("Private error", json, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class GreetingEvaluator : IEvaluator
    {
        public IReadOnlyCollection<string> EvaluationMetricNames => ["Greeting", "GreetingLength"];

        public ValueTask<EvaluationResult> EvaluateAsync(
            IEnumerable<ChatMessage> messages,
            ChatResponse modelResponse,
            ChatConfiguration? chatConfiguration = null,
            IEnumerable<EvaluationContext>? additionalContext = null,
            CancellationToken cancellationToken = default
        )
        {
            var valid = modelResponse.Text == "Hello";
            return new(
                new EvaluationResult(
                    new BooleanMetric("Greeting", valid)
                    {
                        Interpretation = new(
                            valid ? EvaluationRating.Good : EvaluationRating.Unacceptable,
                            !valid
                        ),
                    },
                    new NumericMetric("GreetingLength", modelResponse.Text.Length)
                    {
                        Interpretation = new(EvaluationRating.Good, false),
                    }
                )
            );
        }
    }
}
