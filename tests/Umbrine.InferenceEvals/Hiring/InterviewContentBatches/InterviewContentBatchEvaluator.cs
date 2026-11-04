using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.InterviewContentBatches;

public sealed class InterviewContentBatchEvaluator(
    InterviewContentBatchInput input,
    bool preservePrompts
) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        ["DomainValidity", "HumanFieldPreservation"];

    public async ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        InterviewContentBatchProposal? Read(string text)
        {
            try
            {
                return InterviewContentDraftAgent.ReadBatchProposal(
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
                "HumanFieldPreservation",
                (string text) =>
                    Read(text) is { } proposal
                    && (
                        !preservePrompts
                        || input.CurrentDraft is { } original
                            && original
                                .Items.Select(item => (item.Text.Name, item.Text.Prompt))
                                .SequenceEqual(
                                    proposal.Items.Select(item =>
                                        (item.Text.Name, item.Text.Prompt)
                                    )
                                )
                    )
            )
        );
        var result = await checks.EvaluateAsync(
            [new EvalItem(messages.Concat(modelResponse.Messages).ToArray())],
            cancellationToken: cancellationToken
        );
        return result.Items.Single();
    }
}
