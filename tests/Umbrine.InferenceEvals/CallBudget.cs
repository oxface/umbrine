using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals;

// Shared by generation and judges; counts physical calls, including tool loops.
public sealed class CallBudget(int maximum)
{
    private int calls;
    public int Calls => Volatile.Read(ref calls);

    public IChatClient Wrap(IChatClient client) => new BudgetClient(client, this);

    private void Spend()
    {
        if (Interlocked.Increment(ref calls) > maximum)
        {
            Interlocked.Decrement(ref calls);
            throw new InferenceException(InferenceFailure.CallLimit);
        }
    }

    private sealed class BudgetClient(IChatClient inner, CallBudget budget)
        : DelegatingChatClient(inner)
    {
        public override Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            budget.Spend();
            return base.GetResponseAsync(messages, options, cancellationToken);
        }

        public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default
        )
        {
            budget.Spend();
            await foreach (
                var update in base.GetStreamingResponseAsync(messages, options, cancellationToken)
            )
                yield return update;
        }
    }
}
