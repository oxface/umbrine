using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Inference;
using Umbrine.InferenceEvals.Hiring.InterviewContent;

namespace Umbrine.InferenceEvals.Hiring.InterviewContentBatches;

public sealed class InterviewContentBatchEvaluator(
    InterviewContentBatchInput input,
    bool preservePrompts,
    IReadOnlyList<InterviewDurationRange>? expectedTimings = null,
    bool preserveDuration = false
) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        ["DomainValidity", "HumanFieldPreservation", "DurationEstimate"];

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
                "DurationEstimate",
                (string text) =>
                    Read(text) is { } proposal
                    && (
                        preserveDuration
                            ? input.CurrentDraft is { } original
                                && original
                                    .Items.Select(item => item.Text.EstimatedMinutes)
                                    .SequenceEqual(
                                        proposal.Items.Select(item => item.Text.EstimatedMinutes)
                                    )
                            : (
                                input.CurrentDraft is not null
                                || proposal.Items.All(item => item.Text.EstimatedMinutes > 0)
                            )
                                && (
                                    expectedTimings is null
                                    || expectedTimings.Count == proposal.Items.Count
                                        && proposal
                                            .Items.Select(
                                                (item, index) =>
                                                    expectedTimings[index]
                                                        .Includes(item.Text.EstimatedMinutes)
                                            )
                                            .All(matches => matches)
                                )
                    )
            ),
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
