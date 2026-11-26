using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Personnel.Checklists.Drafting;

namespace Umbrine.InferenceEvals.Personnel;

internal sealed class ChecklistDraftEvaluator(ChecklistDraftInput input) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames => ["DomainValidity"];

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
                "DomainValidity",
                (string text) =>
                {
                    try
                    {
                        var proposal = new AgentResponse<ChecklistActivitySuggestions>(
                            new AgentResponse(new ChatMessage(ChatRole.Assistant, text)),
                            JsonSerializerOptions.Web
                        ).Result;
                        ChecklistDraftAgent.ValidateProposal(input, proposal);
                        return true;
                    }
                    catch (Exception error)
                        when (error is JsonException or InvalidOperationException)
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
