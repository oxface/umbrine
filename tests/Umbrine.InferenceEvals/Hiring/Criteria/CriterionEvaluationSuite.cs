using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria.Authoring;

namespace Umbrine.InferenceEvals.Hiring.Criteria;

public static class CriterionEvaluationSuite
{
    public static async Task<AgentEvaluationSuite> LoadAsync(
        bool calibration,
        CancellationToken token
    )
    {
        var resource = calibration ? "judge-calibration.json" : "cases.json";
        using var stream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream($"Umbrine.InferenceEvals.Hiring.Criteria.{resource}")!;
        using var data = new MemoryStream();
        await stream.CopyToAsync(data, token);
        var bytes = data.ToArray();
        var datasetVersion = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var cases = JsonSerializer.Deserialize<CriterionCase[]>(bytes, JsonSerializerOptions.Web)!;
        return new(
            "Hiring.Criterion",
            CriterionDraftAgent.DefaultModel,
            CriterionDraftAgent.CreateDefaultOptions(),
            (client, deployment, options, _) =>
                CriterionDraftAgent.Create(client, deployment, options),
            cases
                .Select(item => new AgentEvaluationScenario(
                    item.Id,
                    new EvalItem(
                        CriterionDraftAgent.CreateMessage(item.Input).Text!,
                        JsonSerializer.Serialize(item.Fixture, JsonSerializerOptions.Web)
                    ),
                    () => [new CriterionEvaluator(item.Input, item.ProtectedFields)],
                    () =>
                        calibration
                            ? [new CriterionQualityEvaluator(item.Input)]
                            :
                            [
                                new RelevanceEvaluator(),
                                new CoherenceEvaluator(),
                                new CriterionQualityEvaluator(item.Input),
                            ],
                    item.ExpectedQuality == false ? [CriterionQualityEvaluator.MetricName] : [],
                    item.Split,
                    item.Tags
                ))
                .ToArray(),
            [
                $"prompt:{CriterionDraftAgent.PromptVersion}",
                $"schema:{CriterionDraftAgent.SchemaVersion}",
                $"quality-rubric:{CriterionQualityEvaluator.RubricVersion}",
                "scorer:criterion-native-v4",
            ],
            calibration ? 1 : 3,
            datasetVersion
        );
    }

    private sealed record CriterionCase(
        string Id,
        CriterionDraftInput Input,
        CriterionDraft Fixture,
        string[] ProtectedFields,
        bool? ExpectedQuality = null,
        string Split = "regression",
        string? LabelRationale = null,
        string[]? Tags = null
    );
}
