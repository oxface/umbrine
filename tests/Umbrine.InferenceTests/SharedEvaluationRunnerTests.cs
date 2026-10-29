using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.Configuration;
using Umbrine.InferenceEvals;

namespace Umbrine.InferenceTests;

public sealed class SharedEvaluationRunnerTests
{
    [Fact]
    public async Task EvaluationRunner_IndependentSuite_RunsWithoutHiringSpecificInputOrCredentials()
    {
        var directory = Path.Combine(Path.GetTempPath(), "umbrine-shared-eval-" + Guid.NewGuid());
        try
        {
            var suite = new AgentEvaluationSuite(
                "Greeting",
                "gpt-6.1-sol",
                new(),
                (client, _, _) => new ChatClientAgent(client, "Return a greeting."),
                [
                    new(
                        "greeting",
                        new EvalItem("Say hello", "Hello"),
                        _ => [new GreetingEvaluator()],
                        () => [],
                        []
                    ),
                ],
                ["suite:greeting"],
                0
            );
            var settings = new EvaluationOptions { OutputDirectory = directory };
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
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class GreetingEvaluator : IEvaluator
    {
        public IReadOnlyCollection<string> EvaluationMetricNames => ["Greeting"];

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
                    }
                )
            );
        }
    }
}
