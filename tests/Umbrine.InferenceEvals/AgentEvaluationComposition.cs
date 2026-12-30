using System.ClientModel;
using System.Diagnostics;
using System.Text.Json;
using Gloaming.Evaluations;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals;

public sealed record AgentEvaluationOutput(ChatResponse Response, string Deployment);

// Consumer projection between native agent/evaluator contracts and Gloaming's typed runner.
internal sealed class AgentEvaluationComposition(
    AgentEvaluationSuite source,
    EvaluationOptions settings,
    InferenceClientOptions provider,
    CancellationTokenSource stop
)
{
    public EvaluationSuite<AgentEvaluationScenario, AgentEvaluationOutput> Suite(
        AgentEvaluationScenario[] cases
    )
    {
        var checks = new List<IEvaluationCheck<AgentEvaluationScenario, AgentEvaluationOutput>>
        {
            new AgentEvaluationCheck(
                "contracts",
                "native-contracts-v1",
                cases
                    .SelectMany(x => x.CreateChecks())
                    .SelectMany(x => x.EvaluationMetricNames)
                    .Distinct(StringComparer.Ordinal)
                    .ToArray(),
                async (observation, _, token) =>
                    await new CompositeEvaluator(observation.Input.CreateChecks()).EvaluateAsync(
                        observation.Input.Item.Split().QueryMessages,
                        observation.Actual.Response,
                        cancellationToken: token
                    )
            ),
        };
        if (settings.Judge)
        {
            var expectedVerdicts = cases.Any(item => item.ExpectedFailedMetrics.Count > 0);
            checks.Add(
                new AgentEvaluationCheck(
                    "judges",
                    expectedVerdicts ? "native-judge-expectations-v2" : "native-judges-v2",
                    expectedVerdicts
                        ? ["JudgeExpectation"]
                        : cases
                            .SelectMany(item => item.CreateJudges())
                            .SelectMany(judge => judge.EvaluationMetricNames)
                            .Distinct(StringComparer.Ordinal)
                            .ToArray(),
                    (observation, execution, token) =>
                        EvaluateJudgesAsync(observation, execution, expectedVerdicts, token),
                    IsJudge: true
                )
            );
        }

        return new(
            source.Name,
            source.DatasetVersion,
            cases
                .Select(item => new EvaluationCase<AgentEvaluationScenario, AgentEvaluationOutput>(
                    item.Id,
                    () =>
                        item with
                        {
                            Item = new EvalItem(
                                item.Item.Split()
                                    .QueryMessages.Concat([
                                        new ChatMessage(ChatRole.Assistant, item.Item.Response),
                                    ])
                                    .ToArray()
                            ),
                        },
                    new(
                        new ChatResponse(new ChatMessage(ChatRole.Assistant, item.Item.Response)),
                        "recorded-fixture"
                    ),
                    [item.Split, .. item.Tags ?? []]
                ))
                .ToArray(),
            checks
        );
    }

    public IEvaluationTarget<AgentEvaluationScenario, AgentEvaluationOutput> Target(string model)
    {
        var options = source.DefaultOptions.Clone();
        if (settings.MaxOutputTokens is { } maximum)
            options.MaxOutputTokens = maximum;
        if (settings.ReasoningEffort is { } reasoning)
            options.Reasoning = new() { Effort = EvaluationJudges.ParseReasoning(reasoning) };
        var deployment =
            settings.Live && !settings.Calibration ? provider.Model(model) : "offline-fixture";
        return new AgentEvaluationTarget(
            model,
            string.Join(';', source.VersionTags),
            settings.Calibration ? EvaluationExecutionKind.Recorded
                : settings.Live ? EvaluationExecutionKind.Live
                : EvaluationExecutionKind.Fixture,
            async (input, execution, token) =>
            {
                if (settings.Calibration)
                    return new(
                        new ChatResponse(new ChatMessage(ChatRole.Assistant, input.Item.Response)),
                        deployment
                    );
                using var client = settings.Live
                    ? execution.WrapChatClient(
                        InferenceChatClientFactory.Create(provider, model, settings.TimeoutSeconds)
                    )
                    : source.CreateFixtureClient?.Invoke(input)
                        ?? new FixtureChatClient(input.Item.Response);
                var watch = Stopwatch.StartNew();
                try
                {
                    var response = await source.RunAsync(
                        client,
                        deployment,
                        options.Clone(),
                        input,
                        token
                    );
                    execution.RecordArtifact(
                        "generation-ms",
                        JsonSerializer.SerializeToElement(watch.ElapsedMilliseconds)
                    );
                    return new(response, deployment);
                }
                catch (Exception error) when (IsFatalProviderFailure(error))
                {
                    await stop.CancelAsync();
                    throw;
                }
            },
            new Dictionary<string, string>
            {
                ["provider"] = settings.Live ? provider.Provider : "fixture",
                ["deployment"] = deployment,
                ["reasoning"] = options.Reasoning?.Effort.ToString() ?? "unspecified",
                ["max-output"] = options.MaxOutputTokens?.ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                ) ?? "unspecified",
                ["judge-model"] = settings.JudgeModel,
                ["judge-reasoning"] = settings.JudgeReasoningEffort,
                ["judge-max-output"] = settings.JudgeMaxOutputTokens.ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                ),
            }
        );
    }

    private async ValueTask<EvaluationResult> EvaluateJudgesAsync(
        EvaluationObservation<AgentEvaluationScenario, AgentEvaluationOutput> observation,
        EvaluationExecution execution,
        bool expectedVerdicts,
        CancellationToken token
    )
    {
        var scenario = observation.Input;
        using var client = execution.WrapChatClient(
            EvaluationJudges.CreateClient(provider, settings)
        );
        var judges = scenario.CreateJudges();
        EvaluationResult raw;
        try
        {
            raw = await new CompositeEvaluator(judges).EvaluateAsync(
                scenario.Item.Split().QueryMessages,
                observation.Actual.Response,
                new ChatConfiguration(client),
                cancellationToken: token
            );
        }
        catch (Exception error) when (IsFatalProviderFailure(error))
        {
            await stop.CancelAsync();
            throw;
        }

        if (!expectedVerdicts)
            return raw;

        // Preserve actual judge scores/diagnostics. Expected-negative calibration is Umbrine policy;
        // it must not invert or overwrite a judge's original metric in either report.
        execution.RecordArtifact("judge-metrics", JsonSerializer.SerializeToElement(raw));
        var names = judges.SelectMany(x => x.EvaluationMetricNames).ToArray();
        var matched =
            scenario.ExpectedFailedMetrics.Count == 0
                ? Gloaming.Evaluations.EvaluationGate.Passed(raw, names)
                : CalibrationExpectations.MatchesExpectedFailures(
                    raw,
                    names,
                    [],
                    scenario.ExpectedFailedMetrics
                );
        return new(
            new BooleanMetric("JudgeExpectation", matched)
            {
                Interpretation = new(
                    matched ? EvaluationRating.Good : EvaluationRating.Unacceptable,
                    !matched
                ),
            }
        );
    }

    private static bool IsFatalProviderFailure(Exception error) =>
        error.GetBaseException()
            is ClientResultException { Status: 401 or 403 or 429 }
                or InferenceException
                {
                    Failure: InferenceFailure.Authentication
                        or InferenceFailure.RateLimited
                        or InferenceFailure.CallLimit
                };
}
