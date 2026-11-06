using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Umbrine.Inference.Allowance;

// Both native call shapes reserve before contacting the provider; SDK retries remain disabled.
public sealed class AllowanceChatClient(
    IChatClient inner,
    IInferenceAllowance allowance,
    Guid organization
) : DelegatingChatClient(inner)
{
    private async Task<ChatMessage[]> Reserve(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options,
        CancellationToken token
    )
    {
        var input = messages.ToArray();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(input, JsonSerializerOptions.Web).Length;
        // Bound encoded transport size separately from native token-based history compaction.
        if (bytes > 2 * 1024 * 1024)
            throw new InferenceAllowanceException("inference.input-too-large");
        // UTF-8 bytes conservatively bound text tokens; include schema/instruction overhead.
        // This first policy retains reservations rather than billing estimated usage as actual.
        await allowance.ReserveAsync(
            organization,
            bytes + 16000L + (options?.MaxOutputTokens ?? 4096),
            token
        );
        return input;
    }

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    ) =>
        await base.GetResponseAsync(
            await Reserve(messages, options, cancellationToken),
            options,
            cancellationToken
        );

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var input = await Reserve(messages, options, cancellationToken);
        await foreach (
            var update in base.GetStreamingResponseAsync(input, options, cancellationToken)
        )
            yield return update;
    }
}
