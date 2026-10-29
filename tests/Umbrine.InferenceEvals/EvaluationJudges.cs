using Microsoft.Extensions.AI;
using Umbrine.Inference.Foundry;

namespace Umbrine.InferenceEvals;

public static class EvaluationJudges
{
    public static IChatClient CreateClient(
        FoundryOptions foundry,
        EvaluationOptions settings,
        CallBudget budget
    ) =>
        budget.Wrap(
            FoundryChatClientFactory
                .Create(foundry, settings.JudgeModel, settings.TimeoutSeconds)
                .AsBuilder()
                .ConfigureOptions(options =>
                {
                    options.ModelId = foundry.Deployment(settings.JudgeModel);
                    options.MaxOutputTokens = settings.JudgeMaxOutputTokens;
                    options.Reasoning = new()
                    {
                        Effort = ParseReasoning(settings.JudgeReasoningEffort),
                    };
                    // These built-in judges set sampling fields unsupported by our selected judge models.
                    // This is judge configuration, not a policy applied to other agents or providers.
                    options.Temperature = null;
                    options.TopP = null;
                    options.PresencePenalty = null;
                    options.FrequencyPenalty = null;
                })
                .Build()
        );

    public static ReasoningEffort ParseReasoning(string value) =>
        value switch
        {
            "low" => ReasoningEffort.Low,
            "medium" => ReasoningEffort.Medium,
            "high" => ReasoningEffort.High,
            _ => throw new ArgumentException("Select low, medium or high reasoning effort."),
        };
}
