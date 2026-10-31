using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace Umbrine.InferenceEvals;

// Suite configuration over native MAF cases/evaluators; results and reports remain Microsoft-owned.
public sealed record AgentEvaluationSuite(
    string Name,
    string DefaultModel,
    ChatOptions DefaultOptions,
    Func<IChatClient, string, ChatOptions, AgentEvaluationScenario, AIAgent> CreateAgent,
    IReadOnlyList<AgentEvaluationScenario> Scenarios,
    IReadOnlyList<string> VersionTags,
    int JudgeCallsPerScenario,
    string DatasetVersion,
    int MaxGenerationCalls = 1
);

public sealed record AgentEvaluationScenario(
    string Id,
    EvalItem Item,
    Func<IReadOnlyList<IEvaluator>> CreateChecks,
    Func<IReadOnlyList<IEvaluator>> CreateJudges,
    IReadOnlyList<string> ExpectedFailedMetrics,
    string Split = "regression",
    IReadOnlyList<string>? Tags = null
);
