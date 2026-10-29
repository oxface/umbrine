using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Umbrine.InferenceEvals;

public sealed class FixtureChatClient(string response) : IChatClient
{
    public static FixtureChatClient From<T>(T response) =>
        new(JsonSerializer.Serialize(response, JsonSerializerOptions.Web));

    public List<ChatMessage[]> Requests { get; } = [];
    public List<ChatOptions?> Options { get; } = [];

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        Requests.Add(messages.ToArray());
        Options.Add(options?.Clone());
        return Task.FromResult(
            new ChatResponse(new ChatMessage(ChatRole.Assistant, response))
            {
                ModelId = "offline-fixture",
                ResponseId = "fixture-" + Requests.Count,
                FinishReason = ChatFinishReason.Stop,
            }
        );
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates())
            yield return update;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType == typeof(ChatClientMetadata)
            ? new ChatClientMetadata("offline-fixture", defaultModelId: "offline-fixture")
            : null;

    public void Dispose() { }
}
