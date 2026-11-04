using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;

namespace Umbrine.Server.Inference;

internal sealed class HiringChatClientFactory(IOptions<InferenceClientOptions> options)
    : IHiringChatClientFactory
{
    public bool IsAvailable => !string.IsNullOrWhiteSpace(options.Value.ApiKey);

    public IChatClient Create(string model) =>
        IsAvailable
            ? InferenceChatClientFactory.Create(options.Value, model)
            : new UnavailableChatClient();

    private sealed class UnavailableChatClient : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new InvalidOperationException("Inference is not configured.");

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default
        )
        {
            await GetResponseAsync(messages, options, cancellationToken);
            yield break;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }
}
