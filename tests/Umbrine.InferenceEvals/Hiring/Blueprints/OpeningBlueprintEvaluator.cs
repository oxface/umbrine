using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Openings.Blueprints.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.Blueprints;

public sealed class OpeningBlueprintEvaluator(
    OpeningBlueprintDraftInput input,
    int? expectedBudget,
    string? protectedSection
) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        ["DomainValidity", "BudgetPreservation", "ProtectedSection"];

    public async ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        OpeningBlueprintContent? Read(string text)
        {
            try
            {
                return OpeningBlueprintDraftAgent.ReadProposal(
                    new AgentResponse(new ChatMessage(ChatRole.Assistant, text)),
                    input
                );
            }
            catch (InferenceException)
            {
                return null;
            }
        }

        var checks = new LocalEvaluator(
            FunctionEvaluator.Create("DomainValidity", (string text) => Read(text) is not null),
            FunctionEvaluator.Create(
                "BudgetPreservation",
                (string text) =>
                    expectedBudget is null || Read(text)?.TotalMinutes == expectedBudget
            ),
            FunctionEvaluator.Create(
                "ProtectedSection",
                (string text) =>
                    protectedSection is null
                    || Read(text) is { } proposal
                        && JsonSerializer.Serialize(
                            proposal.Sections.SingleOrDefault(x => x.Key == protectedSection)
                        )
                            == JsonSerializer.Serialize(
                                input.CurrentDraft.Sections.Single(x => x.Key == protectedSection)
                            )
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
