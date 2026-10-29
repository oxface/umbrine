using System.Text.Json;
using Gloaming.Evaluations;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.Hiring.Criteria;

namespace Umbrine.InferenceTests;

public sealed class EvaluationReportProjectionTests
{
    [Fact]
    public async Task EvaluationReports_ExpectedNegativeJudge_RetainsFailedNativeScoreAlongsidePassingExpectation()
    {
        var directory = Path.Combine(Path.GetTempPath(), "umbrine-judge-report-" + Guid.NewGuid());
        try
        {
            var suite = await CriterionEvaluationSuite.LoadAsync(
                true,
                TestContext.Current.CancellationToken
            );
            var scenario = suite.Scenarios.First(x => x.ExpectedFailedMetrics.Count > 0);
            var raw = new EvaluationResult(
                new BooleanMetric("CriterionQuality", false)
                {
                    Interpretation = new(EvaluationRating.Unacceptable, true),
                }
            );
            var matched = new EvaluationResult(
                new BooleanMetric("JudgeExpectation", true)
                {
                    Interpretation = new(EvaluationRating.Good, false),
                }
            );
            var now = DateTimeOffset.UtcNow;
            var report = new EvaluationReport<AgentEvaluationOutput>(
                "projection",
                suite.Name,
                "fixture-v1",
                now,
                now,
                new(),
                [
                    new(
                        "fixed-proposal",
                        "v1",
                        EvaluationExecutionKind.Recorded,
                        new Dictionary<string, string>()
                    ),
                ],
                [new("judges", "v1", ["JudgeExpectation"], true)],
                [
                    new(
                        scenario.Id,
                        "fixed-proposal",
                        1,
                        EvaluationStatus.Passed,
                        true,
                        new(
                            new ChatResponse(
                                new ChatMessage(ChatRole.Assistant, scenario.Item.Response)
                            ),
                            "recorded-fixture"
                        ),
                        matched,
                        TimeSpan.Zero,
                        0,
                        null,
                        new Dictionary<string, JsonElement>
                        {
                            ["judge-metrics"] = JsonSerializer.SerializeToElement(raw),
                        }
                    ),
                ],
                [],
                0
            );
            await EvaluationReports.WriteAsync(
                report,
                suite,
                [scenario],
                new()
                {
                    OutputDirectory = directory,
                    Live = true,
                    Judge = true,
                    Calibration = true,
                }
            );

            using var native = JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    Path.Combine(directory, "projection", "report.json"),
                    TestContext.Current.CancellationToken
                )
            );
            var metrics = native
                .RootElement.GetProperty("scenarioRunResults")[0]
                .GetProperty("evaluationResult")
                .GetProperty("metrics");
            Assert.False(metrics.GetProperty("CriterionQuality").GetProperty("value").GetBoolean());
            Assert.True(
                metrics
                    .GetProperty("CriterionQuality")
                    .GetProperty("interpretation")
                    .GetProperty("failed")
                    .GetBoolean()
            );
            Assert.True(metrics.GetProperty("JudgeExpectation").GetProperty("value").GetBoolean());
            using var ledger = JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    Path.Combine(directory, "projection", "run.json"),
                    TestContext.Current.CancellationToken
                )
            );
            Assert.True(ledger.RootElement.GetProperty("passed").GetBoolean());
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}
