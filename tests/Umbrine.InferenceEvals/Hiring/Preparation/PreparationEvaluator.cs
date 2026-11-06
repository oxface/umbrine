using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Considerations.Preparation.Authoring;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.InferenceEvals.Hiring.Preparation;

internal sealed class PreparationEvaluator(
    InterviewPreparationDraftInput input,
    IReadOnlyList<PreparationCatalogueItem> catalogue
) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames => ["PreparationAdmission"];

    public async ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        var checks = new LocalEvaluator(
            FunctionEvaluator.Create(
                "PreparationAdmission",
                (string text) =>
                {
                    try
                    {
                        var proposal = JsonSerializer.Deserialize<InterviewPreparationProposal>(
                            text,
                            InterviewPreparationDraftAgent.Json
                        )!;
                        PreparationProposalRules.Validate(proposal, input, catalogue);
                        return true;
                    }
                    catch (Exception error)
                        when (error is JsonException or HiringValidationException)
                    {
                        return false;
                    }
                }
            )
        );
        return (
            await checks.EvaluateAsync(
                [new EvalItem(messages.Concat(modelResponse.Messages).ToArray())],
                cancellationToken: cancellationToken
            )
        ).Items.Single();
    }
}
