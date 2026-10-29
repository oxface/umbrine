using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.Configuration;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Inference;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.Hiring.Criteria;
using Umbrine.InferenceTests.Hiring.Criteria;

namespace Umbrine.InferenceTests;

public sealed class NativeEvaluationTests
{
    [Fact]
    public async Task EvaluationGate_Calibration_RequiresExpectedQualityFailureAndValidDomain()
    {
        using var client = FixtureChatClient.From(CriterionExamples.Draft);
        var response = await client.GetResponseAsync(
            [],
            cancellationToken: TestContext.Current.CancellationToken
        );
        var evaluator = new CriterionEvaluator(new("Assess HTTP APIs", null, ""), []);
        var result = await evaluator.EvaluateAsync(
            [],
            response,
            cancellationToken: TestContext.Current.CancellationToken
        );
        result.Metrics["CriterionQuality"] = new BooleanMetric("CriterionQuality", false)
        {
            Interpretation = new(EvaluationRating.Unacceptable, true),
        };
        Assert.True(
            EvaluationGate.MatchesExpectedFailures(
                result,
                [.. evaluator.EvaluationMetricNames, "CriterionQuality"],
                evaluator.EvaluationMetricNames,
                ["CriterionQuality"]
            )
        );
        Assert.False(
            EvaluationGate.MatchesExpectedFailures(
                result,
                [.. evaluator.EvaluationMetricNames, "CriterionQuality", "Coherence"],
                evaluator.EvaluationMetricNames,
                ["CriterionQuality"]
            )
        );
        result
            .Metrics["CriterionQuality"]
            .AddDiagnostics(
                new EvaluationDiagnostic(
                    EvaluationDiagnosticSeverity.Error,
                    "Synthetic judge error"
                )
            );
        Assert.False(
            EvaluationGate.MatchesExpectedFailures(
                result,
                [.. evaluator.EvaluationMetricNames, "CriterionQuality"],
                evaluator.EvaluationMetricNames,
                ["CriterionQuality"]
            )
        );
        Assert.False(EvaluationGate.Passed(new EvaluationResult(), []));
    }

    [Theory]
    [InlineData("levelStructure", "description", true)]
    [InlineData("levelStructure", "key", false)]
    [InlineData("levels", "description", false)]
    public async Task CriterionEvaluator_ProtectedFieldChange_AppliesRequestedPreservationRule(
        string protection,
        string change,
        bool expected
    )
    {
        var original = CriterionExamples.Draft;
        var level = original.Levels[0] with
        {
            Description =
                change == "description"
                    ? "Explains concepts with guidance."
                    : original.Levels[0].Description,
            Key = change == "key" ? "different" : original.Levels[0].Key,
        };
        using var client = FixtureChatClient.From(
            original with
            {
                Levels = [level, .. original.Levels.Skip(1)],
            }
        );
        var response = await client.GetResponseAsync(
            [],
            cancellationToken: TestContext.Current.CancellationToken
        );
        var evaluator = new CriterionEvaluator(
            new("Keep the rubric meaning", original, ""),
            [protection]
        );
        var result = await evaluator.EvaluateAsync(
            [],
            response,
            cancellationToken: TestContext.Current.CancellationToken
        );
        Assert.Equal(expected, EvaluationGate.Passed(result, evaluator.EvaluationMetricNames));
    }

    [Fact]
    public void EvaluationGate_MissingUnknownOrErroredMetric_FailsScenario()
    {
        Assert.False(EvaluationGate.Passed(new EvaluationResult(), ["Relevance"]));
        var metric = new NumericMetric("Relevance", 5)
        {
            Interpretation = new(EvaluationRating.Unknown, false),
        };
        Assert.False(EvaluationGate.Passed(new EvaluationResult(metric), ["Relevance"]));
        metric.Interpretation = new(EvaluationRating.Good, false);
        metric.AddDiagnostics(
            new EvaluationDiagnostic(EvaluationDiagnosticSeverity.Error, "Synthetic judge failure")
        );
        Assert.False(EvaluationGate.Passed(new EvaluationResult(metric), ["Relevance"]));
    }

    [Fact]
    public async Task CallBudget_CombinedGenerationAndJudgeCalls_RejectsOverLimitBeforeTransport()
    {
        var budget = new CallBudget(1);
        using var primary = budget.Wrap(FixtureChatClient.From(CriterionExamples.Draft));
        using var judge = budget.Wrap(FixtureChatClient.From(CriterionExamples.Draft));
        await primary.GetResponseAsync(
            [],
            cancellationToken: TestContext.Current.CancellationToken
        );
        var error = await Assert.ThrowsAsync<InferenceException>(() =>
            judge.GetResponseAsync([], cancellationToken: TestContext.Current.CancellationToken)
        );
        Assert.Equal(InferenceFailure.CallLimit, error.Failure);
        Assert.Equal(1, budget.Calls);
    }

    [Fact]
    public async Task EvaluationRunner_JudgedMatrixOverBudget_RejectsBeforeLoadingCredentials()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Evaluation:Live"] = "true",
                    ["Evaluation:Judge"] = "true",
                    ["Evaluation:MaxCalls"] = "12",
                    ["Evaluation:Models"] = "gpt-6.1-terra,gpt-6.1-sol",
                }
            )
            .Build();
        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            EvaluationRunner.RunAsync(config, TestContext.Current.CancellationToken)
        );
        Assert.Contains("including judges", error.Message);
    }

    [Fact]
    public async Task EvaluationRunner_OfflineCriterion_WritesNativeReportsWithoutCredentials()
    {
        var directory = Path.Combine(Path.GetTempPath(), "umbrine-native-eval-" + Guid.NewGuid());
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Evaluation:OutputDirectory"] = directory,
                        ["Evaluation:Case"] = "refine-description",
                    }
                )
                .Build();
            Assert.Equal(
                0,
                await EvaluationRunner.RunAsync(config, TestContext.Current.CancellationToken)
            );
            Assert.Single(
                Directory.GetFiles(directory, "report.html", SearchOption.AllDirectories)
            );
            var report = Directory
                .GetFiles(directory, "report.json", SearchOption.AllDirectories)
                .Single();
            var json = await File.ReadAllTextAsync(report, TestContext.Current.CancellationToken);
            Assert.Contains("Preservation", json);
            Assert.Contains("offline-fixture", json);
            Assert.DoesNotContain("\"Relevance\"", json);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}
