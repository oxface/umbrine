using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Considerations.Briefs.Authoring;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.Briefs;

public sealed class CandidateBriefEvaluator(CandidateBriefDraftInput input, bool preserveSummary)
    : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        ["DomainValidity", "ProtectedSummary"];

    public async ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        CandidateBriefContent? Read(string text)
        {
            try
            {
                return CandidateBriefDraftAgent.ReadProposal(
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
                "ProtectedSummary",
                (string text) =>
                    !preserveSummary || Read(text)?.Summary == input.CurrentDraft.Summary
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
