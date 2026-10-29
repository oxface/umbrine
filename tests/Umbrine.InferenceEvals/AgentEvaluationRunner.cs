using System.ClientModel;
using System.Diagnostics;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Reporting;
using Microsoft.Extensions.AI.Evaluation.Reporting.Storage;
using Microsoft.Extensions.Configuration;
using Umbrine.Inference;
using Umbrine.Inference.Foundry;

namespace Umbrine.InferenceEvals;

public static partial class EvaluationRunner
{
    public static async Task<int> RunSuiteAsync(
        AgentEvaluationSuite suite,
        IConfiguration configuration,
        EvaluationOptions settings,
        CancellationToken cancellationToken
    )
    {
        settings.Validate();
        var cases = suite
            .Scenarios.Where(item =>
                (settings.Case.Length == 0 || item.Id == settings.Case)
                && (settings.CalibrationSplit == "all" || item.Split == settings.CalibrationSplit)
            )
            .ToArray();
        if (cases.Length == 0)
            throw new ArgumentException("No matching evaluation scenarios.");

        var models = settings.Calibration
            ? ["fixed-proposal"]
            : (
                string.IsNullOrWhiteSpace(settings.Models) ? suite.DefaultModel : settings.Models
            ).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (models.Length == 0)
            throw new ArgumentException("Select at least one model.");
        var operations = checked(cases.Length * models.Length * settings.Repetitions);
        var expectedCalls = settings.Live
            ? checked(
                operations
                * (
                    (settings.Calibration ? 0 : 1)
                    + (settings.Judge ? suite.JudgeCallsPerScenario : 0)
                )
            )
            : 0;
        if (operations > 100 || expectedCalls > settings.MaxCalls)
            throw new ArgumentException(
                "The selected matrix exceeds Evaluation:MaxCalls, including judges."
            );
        var foundry = configuration.GetSection("Foundry").Get<FoundryOptions>() ?? new();
        foreach (
            var model in (settings.Calibration ? Array.Empty<string>() : models).Concat(
                settings.Judge ? [settings.JudgeModel] : Array.Empty<string>()
            )
        )
        {
            if (model is not ("gpt-6.1-terra" or "gpt-6.1-sol"))
                throw new ArgumentException("Unknown evaluation model.");
            if (settings.Live)
                _ = foundry.Deployment(model);
        }

        var execution =
            DateTimeOffset.UtcNow.ToString(
                "yyyyMMddTHHmmssfffZ",
                System.Globalization.CultureInfo.InvariantCulture
            )
            + "-"
            + Guid.NewGuid().ToString("N")[..8];
        var output = Path.GetFullPath(settings.OutputDirectory);
        var budget = new CallBudget(settings.MaxCalls);
        using var judge = settings.Judge
            ? EvaluationJudges.CreateClient(foundry, settings, budget)
            : null;
        ReportingConfiguration? reporting = null;
        var allPassed = true;
        Console.WriteLine(
            $"{(settings.Calibration ? "LIVE JUDGE CALIBRATION" : settings.Live ? "LIVE" : "OFFLINE FIXTURES")}: {operations} operations; up to {expectedCalls} provider calls including judges; retries=0."
        );

        try
        {
            foreach (var model in models)
            {
                foreach (var scenario in cases)
                {
                    for (var repetition = 1; repetition <= settings.Repetitions; repetition++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        using var client =
                            settings.Live && !settings.Calibration
                                ? budget.Wrap(
                                    FoundryChatClientFactory.Create(
                                        foundry,
                                        model,
                                        settings.TimeoutSeconds
                                    )
                                )
                                : new FixtureChatClient(scenario.Item.Response);
                        var deployment =
                            settings.Live && !settings.Calibration
                                ? foundry.Deployment(model)
                                : "offline-fixture";
                        var options = suite.DefaultOptions.Clone();
                        if (settings.MaxOutputTokens is { } maximumOutput)
                            options.MaxOutputTokens = maximumOutput;
                        if (settings.ReasoningEffort is { } reasoning)
                            options.Reasoning = new()
                            {
                                Effort = EvaluationJudges.ParseReasoning(reasoning),
                            };
                        var agent = suite.CreateAgent(client, deployment, options);
                        var messages = scenario.Item.Split().QueryMessages;
                        ChatResponse response;
                        string? failure = null;
                        var watch = Stopwatch.StartNew();
                        try
                        {
                            response = settings.Calibration
                                ? new ChatResponse(
                                    new ChatMessage(ChatRole.Assistant, scenario.Item.Response)
                                )
                                : (
                                    await agent.RunAsync(
                                        messages,
                                        cancellationToken: cancellationToken
                                    )
                                ).AsChatResponse();
                        }
                        catch (Exception error) when (error is not OperationCanceledException)
                        {
                            failure = error switch
                            {
                                InferenceException inference => inference.Failure.ToString(),
                                ClientResultException { Status: 401 or 403 } => nameof(
                                    InferenceFailure.Authentication
                                ),
                                ClientResultException { Status: 429 } => nameof(
                                    InferenceFailure.RateLimited
                                ),
                                _ => error.GetType().Name,
                            };
                            response = new ChatResponse(new ChatMessage(ChatRole.Assistant, ""))
                            {
                                ModelId = deployment,
                            };
                        }

                        var evaluators = scenario.CreateChecks(failure).ToList();
                        if (settings.Judge && failure is null)
                            evaluators.AddRange(scenario.CreateJudges());
                        reporting = DiskBasedReportingConfiguration.Create(
                            storageRootPath: output,
                            evaluators: evaluators,
                            chatConfiguration: settings.Judge && failure is null
                                ? new ChatConfiguration(judge!)
                                : null,
                            enableResponseCaching: false,
                            executionName: execution,
                            tags:
                            [
                                settings.Live ? "live" : "fixture",
                                $"model:{model}",
                                .. suite.VersionTags,
                                $"generation-ms:{watch.ElapsedMilliseconds}",
                                $"reasoning:{options.Reasoning?.Effort}",
                                $"max-output:{options.MaxOutputTokens}",
                                $"timeout-seconds:{settings.TimeoutSeconds}",
                                $"judge-model:{settings.JudgeModel}",
                                $"judge-reasoning:{settings.JudgeReasoningEffort}",
                                $"judge-max-output:{settings.JudgeMaxOutputTokens}",
                                $"judges:{settings.Judge}",
                                $"calibration:{settings.Calibration}",
                                $"expected-failures:{string.Join(',', scenario.ExpectedFailedMetrics)}",
                                $"split:{scenario.Split}",
                            ]
                        );
                        await using (
                            var run = await reporting.CreateScenarioRunAsync(
                                $"{suite.Name}.{scenario.Id}.{model}",
                                iterationName: repetition.ToString(
                                    System.Globalization.CultureInfo.InvariantCulture
                                ),
                                cancellationToken: cancellationToken
                            )
                        )
                        {
                            var result = await run.EvaluateAsync(
                                messages,
                                response,
                                cancellationToken: cancellationToken
                            );
                            var passed = EvaluationGate.Passed(
                                result,
                                evaluators.SelectMany(evaluator => evaluator.EvaluationMetricNames)
                            );
                            var matched =
                                scenario.ExpectedFailedMetrics.Count == 0
                                    ? passed
                                    : EvaluationGate.MatchesExpectedFailures(
                                        result,
                                        evaluators.SelectMany(evaluator =>
                                            evaluator.EvaluationMetricNames
                                        ),
                                        scenario
                                            .CreateChecks(null)
                                            .SelectMany(evaluator =>
                                                evaluator.EvaluationMetricNames
                                            ),
                                        scenario.ExpectedFailedMetrics
                                    );
                            allPassed &= matched;
                            Console.WriteLine(
                                $"{scenario.Id} / {model} / {repetition}: {(matched ? "matched expectation" : "failed; inspect native report")}"
                            );
                            if (
                                result.Metrics.Values.Any(metric =>
                                    metric.Diagnostics?.Any(diagnostic =>
                                        diagnostic.Severity == EvaluationDiagnosticSeverity.Error
                                    ) == true
                                )
                            )
                                return 1;
                        }

                        if (
                            failure
                            is nameof(InferenceFailure.Authentication)
                                or nameof(InferenceFailure.RateLimited)
                                or nameof(InferenceFailure.CallLimit)
                        )
                            return 1;
                    }
                }
            }
        }
        finally
        {
            await EvaluationReports.WriteAsync(reporting, execution, output, budget);
        }

        return allPassed ? 0 : 1;
    }
}
