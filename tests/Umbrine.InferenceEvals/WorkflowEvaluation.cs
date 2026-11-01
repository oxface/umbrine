using System.Text.Json;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Umbrine.InferenceEvals;

/// <summary>Evaluates a production proposal graph through native execution up to its typed human-review request.</summary>
internal static class WorkflowEvaluation
{
    internal static async Task<ChatResponse> RunToReviewAsync<TInput, TReview, TOutput>(
        Workflow workflow,
        TInput input,
        Func<TReview, TOutput> selectProposal,
        string model,
        CancellationToken cancellationToken
    )
        where TInput : notnull
    {
        await using var run = await InProcessExecution.RunStreamingAsync(
            workflow,
            input,
            cancellationToken: cancellationToken
        );
        var usage = new UsageDetails();
        TOutput? output = default;
        var completed = false;
        await foreach (
            var item in run.WatchStreamAsync(blockOnPendingRequest: false, cancellationToken)
        )
        {
            if (item is WorkflowErrorEvent failure)
                throw failure.Exception
                    ?? new InvalidOperationException("The proposal workflow failed.");
            if (item is AgentResponseEvent response && response.Response.Usage is { } details)
                usage.Add(details);
            if (
                item is RequestInfoEvent request
                && request.Request.TryGetDataAs<TReview>(out var review)
            )
            {
                if (completed)
                    throw new InvalidOperationException(
                        "The proposal workflow produced multiple review requests."
                    );
                output = selectProposal(review);
                completed = true;
            }
        }

        if (!completed)
            throw new InvalidOperationException(
                "The proposal workflow did not reach its typed human-review request."
            );
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(output, JsonSerializerOptions.Web)
            )
        )
        {
            ModelId = model,
            FinishReason = ChatFinishReason.Stop,
            Usage = usage,
        };
    }
}
