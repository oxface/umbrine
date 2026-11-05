using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Contracts;
using Umbrine.Inference;
using Umbrine.Inference.TextFormatting;

namespace Umbrine.InferenceEvals.TextFormatting;

public sealed class TextFormattingEvaluator : IEvaluator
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
                        var proposal = new AgentResponse<FormattedText>(
                            new AgentResponse(new ChatMessage(ChatRole.Assistant, text)),
                            JsonSerializerOptions.Web
                        ).Result;
                        TextFormattingAgent.ValidateProposal(proposal);
                        return true;
                    }
                    catch (Exception error)
                        when (error
                                is InferenceException
                                    or JsonException
                                    or InvalidOperationException
                        )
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
