using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.InterviewContent;

public sealed class InterviewContentEvaluator(
    InterviewContentDraftInput input,
    bool preservePrompt,
    int? expectedMinutes = null,
    bool preserveDuration = false,
    InterviewDurationRange? expectedTiming = null,
    bool preserveText = false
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
        InterviewContentProposal? Read(string text)
        {
            try
            {
                return InterviewContentDraftAgent.ReadProposal(
                    new AgentResponse(new ChatMessage(ChatRole.Assistant, text)),
                    input.Criteria,
                    input.Library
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
                            ? proposal.Text.EstimatedMinutes
                                == input.CurrentDraft.Text.EstimatedMinutes
                            : (
                                expectedMinutes is null
                                || proposal.Text.EstimatedMinutes == expectedMinutes
                            )
                                && (
                                    expectedTiming is null
                                    || expectedTiming.Includes(proposal.Text.EstimatedMinutes)
                                )
                                && (
                                    !string.IsNullOrEmpty(input.CurrentDraft.Text.Prompt)
                                    || proposal.Text.EstimatedMinutes > 0
                                )
                    )
            ),
            FunctionEvaluator.Create(
                "HumanFieldPreservation",
                (string text) =>
                    Read(text) is { } proposal
                    && (
                        !preserveText
                        || proposal.Text with
                        {
                            EstimatedMinutes = input.CurrentDraft.Text.EstimatedMinutes,
                        } == input.CurrentDraft.Text
                    )
                    && (
                        !preservePrompt
                        || (
                            proposal.Text.Name == input.CurrentDraft.Text.Name
                            && proposal.Text.Prompt == input.CurrentDraft.Text.Prompt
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
