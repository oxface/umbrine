using System.Globalization;
using System.Text.Json;
using Gloaming.Evaluations;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Reporting;
using Microsoft.Extensions.AI.Evaluation.Reporting.Formats.Html;
using Microsoft.Extensions.AI.Evaluation.Reporting.Formats.Json;

namespace Umbrine.InferenceEvals;

internal static class EvaluationReports
{
    public static async Task WriteAsync(
        EvaluationReport<AgentEvaluationOutput> report,
        AgentEvaluationSuite suite,
        AgentEvaluationScenario[] cases,
        EvaluationOptions settings
    )
    {
        var directory = Path.Combine(
            Path.GetFullPath(settings.OutputDirectory),
            report.ExecutionId
        );
        Directory.CreateDirectory(directory);
        await using (var ledger = File.Create(Path.Combine(directory, "run.json")))
            await report.WriteJsonAsync(ledger);

        var rows = report
            .Attempts.Where(x => x.OutputAvailable)
            .Select(attempt =>
            {
                var scenario = cases.Single(x => x.Id == attempt.CaseId);
                var target = report.Targets.Single(x => x.Id == attempt.TargetId);
                var metrics = new EvaluationResult(attempt.Metrics.Metrics.Values);
                if (attempt.Artifacts.TryGetValue("judge-metrics", out var raw))
                {
                    var judges =
                        raw.Deserialize<EvaluationResult>()
                        ?? throw new InvalidOperationException("Missing native judge evidence.");
                    foreach (var (name, metric) in judges.Metrics)
                        metrics.Metrics.Add(name, metric);
                }

                return new ScenarioRunResult(
                    $"{suite.Name}.{attempt.CaseId}.{attempt.TargetId}",
                    attempt.Repetition.ToString(CultureInfo.InvariantCulture),
                    report.ExecutionId,
                    report.CompletedAt.UtcDateTime,
                    scenario.Item.Split().QueryMessages,
                    attempt.Output!.Response,
                    metrics,
                    tags:
                    [
                        settings.Live ? "live" : "fixture",
                        $"evidence:{target.Kind}",
                        $"model:{attempt.TargetId}",
                        $"deployment:{attempt.Output.Deployment}",
                        .. suite.VersionTags,
                        $"dataset:{report.DatasetVersion}",
                        .. target.Metadata.Select(x => $"{x.Key}:{x.Value}"),
                        $"status:{attempt.Status}",
                        $"calls:{attempt.ModelCalls}",
                        $"duration-ms:{attempt.Duration.TotalMilliseconds}",
                        $"timeout-seconds:{settings.TimeoutSeconds}",
                        $"judges:{settings.Judge}",
                        $"calibration:{settings.Calibration}",
                        $"expected-failures:{string.Join(',', scenario.ExpectedFailedMetrics)}",
                        $"split:{scenario.Split}",
                    ]
                );
            })
            .ToArray();
        await new HtmlReportWriter(Path.Combine(directory, "report.html")).WriteReportAsync(
            rows,
            CancellationToken.None
        );
        await new JsonReportWriter(Path.Combine(directory, "report.json")).WriteReportAsync(
            rows,
            CancellationToken.None
        );
        Console.WriteLine(
            $"Reports: {directory}. Provider calls: {report.ModelCalls}. Fixture success is not model quality evidence."
        );
    }
}
