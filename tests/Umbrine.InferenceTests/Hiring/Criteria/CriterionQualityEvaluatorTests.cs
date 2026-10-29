using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.Hiring.Criteria;

namespace Umbrine.InferenceTests.Hiring.Criteria;

public sealed class CriterionQualityEvaluatorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CriterionQualityEvaluator_JudgeDecision_MapsToNativeMetricAndGate(
        bool acceptable
    )
    {
        using var client = FixtureChatClient.From(
            new { Acceptable = acceptable, Reason = "Synthetic decision." }
        );
        var evaluator = new CriterionQualityEvaluator(
            new("Preserve the assessment thresholds.", CriterionExamples.Draft, "")
        );
        var response = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(CriterionExamples.Draft, JsonSerializerOptions.Web)
            )
        );
        var result = await evaluator.EvaluateAsync(
            [],
            response,
            new ChatConfiguration(client),
            cancellationToken: TestContext.Current.CancellationToken
        );

        Assert.Equal(
            acceptable,
            Gloaming.Evaluations.EvaluationGate.Passed(result, evaluator.EvaluationMetricNames)
        );
        Assert.Single(client.Requests);
        Assert.Contains("thresholds", Assert.Single(client.Options)!.Instructions);
        Assert.Contains(
            "Preserve the assessment thresholds",
            string.Join("", client.Requests[0].Select(m => m.Text))
        );
    }

    [Fact]
    public async Task CriterionQualityEvaluator_MissingVerdict_RejectsInsteadOfConfirmingNegativeLabel()
    {
        using var client = new FixtureChatClient("""{"reason":"No verdict"}""");
        var evaluator = new CriterionQualityEvaluator(new("Assess HTTP APIs", null, ""));
        await Assert.ThrowsAsync<JsonException>(() =>
            evaluator
                .EvaluateAsync(
                    [],
                    new ChatResponse(new ChatMessage(ChatRole.Assistant, "test")),
                    new ChatConfiguration(client),
                    cancellationToken: TestContext.Current.CancellationToken
                )
                .AsTask()
        );
    }
}
