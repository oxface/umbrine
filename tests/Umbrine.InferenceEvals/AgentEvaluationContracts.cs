using Gloaming.Evaluations;
using Microsoft.Extensions.AI.Evaluation;

namespace Umbrine.InferenceEvals;

internal sealed class AgentEvaluationCheck(
    string id,
    string version,
    IReadOnlyCollection<string> metricNames,
    Func<
        EvaluationObservation<AgentEvaluationScenario, AgentEvaluationOutput>,
        EvaluationExecution,
        CancellationToken,
        ValueTask<EvaluationResult>
    > evaluate,
    bool IsJudge = false
) : IEvaluationCheck<AgentEvaluationScenario, AgentEvaluationOutput>
{
    public string Id => id;
    public string Version => version;
    public IReadOnlyCollection<string> EvaluationMetricNames => metricNames;
    public bool IsJudge { get; } = IsJudge;

    public ValueTask<EvaluationResult> EvaluateAsync(
        EvaluationObservation<AgentEvaluationScenario, AgentEvaluationOutput> observation,
        EvaluationExecution execution,
        CancellationToken cancellationToken
    ) => evaluate(observation, execution, cancellationToken);
}

internal sealed class AgentEvaluationTarget(
    string id,
    string version,
    EvaluationExecutionKind kind,
    Func<
        AgentEvaluationScenario,
        EvaluationExecution,
        CancellationToken,
        ValueTask<AgentEvaluationOutput>
    > execute,
    IReadOnlyDictionary<string, string> metadata
) : IEvaluationTarget<AgentEvaluationScenario, AgentEvaluationOutput>
{
    public string Id => id;
    public string Version => version;
    public EvaluationExecutionKind Kind => kind;
    public IReadOnlyDictionary<string, string> Metadata => metadata;

    public ValueTask<AgentEvaluationOutput> ExecuteAsync(
        AgentEvaluationScenario input,
        EvaluationExecution execution,
        CancellationToken cancellationToken
    ) => execute(input, execution, cancellationToken);
}
