using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.Criteria;

// Bridges MAF local checks into Microsoft's native reporting contract.
public sealed class CriterionEvaluator(
    CriterionDraftInput input,
    IReadOnlyList<string> protectedFields,
    string? executionFailure = null
) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        ["Execution", "DomainValidity", "Preservation"];

    public async ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        var local = new LocalEvaluator(
            FunctionEvaluator.Create(
                "Execution",
                (EvalItem _) =>
                    new EvalCheckResult(
                        executionFailure is null,
                        executionFailure ?? "Completed",
                        "Execution"
                    )
            ),
            FunctionEvaluator.Create("DomainValidity", (string text) => TryRead(text) is not null),
            FunctionEvaluator.Create("Preservation", (string text) => Preserved(TryRead(text)))
        );
        var result = await local.EvaluateAsync(
            [new EvalItem(messages.Concat(modelResponse.Messages).ToArray())],
            cancellationToken: cancellationToken
        );
        return result.Items.Single();
    }

    private bool Preserved(CriterionDraft? proposal) =>
        proposal is not null
        && protectedFields.All(field =>
            field switch
            {
                "name" => proposal.Name == input.CurrentDraft?.Name,
                "description" => proposal.Description == input.CurrentDraft?.Description,
                "levels" => JsonSerializer.Serialize(proposal.Levels)
                    == JsonSerializer.Serialize(input.CurrentDraft?.Levels),
                "levelStructure" => input.CurrentDraft is not null
                    && proposal
                        .Levels.Select(level => (level.Key, level.Label))
                        .SequenceEqual(
                            input.CurrentDraft.Levels.Select(level => (level.Key, level.Label))
                        ),
                _ => throw new ArgumentException("Unknown protected field."),
            }
        );

    private CriterionDraft? TryRead(string text)
    {
        try
        {
            return CriterionDraftAgent.ReadProposal(
                new AgentResponse(new ChatMessage(ChatRole.Assistant, text)),
                input.RatingScale
            );
        }
        catch (InferenceException)
        {
            return null;
        }
    }
}
