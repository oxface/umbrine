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
    private readonly IInferenceRunJournal? journal = allowance as IInferenceRunJournal;

    private async Task<(ChatMessage[] Input, Guid? RunId)> ReserveAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options,
        CancellationToken cancellationToken
    )
    {
        var input = messages.ToArray();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(input, JsonSerializerOptions.Web).Length;
        // Bound encoded transport size separately from native token-based history compaction.
        if (bytes > 2 * 1024 * 1024)
            throw new InferenceAllowanceException("inference.input-too-large");

        // UTF-8 bytes conservatively bound text tokens; include schema/instruction overhead.
        var tokens = bytes + 16000L + (options?.MaxOutputTokens ?? 4096);
        if (journal is not null)
            return (input, await journal.StartAsync(organization, tokens, cancellationToken));

        await allowance.ReserveAsync(organization, tokens, cancellationToken);
        return (input, null);
    }

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        var (input, runId) = await ReserveAsync(messages, options, cancellationToken);
        ChatResponse response;
        try
        {
            response = await base.GetResponseAsync(input, options, cancellationToken);
        }
        catch (Exception)
        {
            await FinishAsync(runId, FailureStatus(cancellationToken), null);
            throw;
        }

        await FinishAsync(runId, InferenceRunStatus.Completed, response.Usage?.TotalTokenCount);
        return response;
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var (input, runId) = await ReserveAsync(messages, options, cancellationToken);
        var status = InferenceRunStatus.Cancelled;
        long? reported = null;
        try
        {
            await using var stream = base.GetStreamingResponseAsync(
                    input,
                    options,
                    cancellationToken
                )
                .GetAsyncEnumerator(cancellationToken);
            while (true)
            {
                bool advanced;
                try
                {
                    advanced = await stream.MoveNextAsync();
                }
                catch (Exception)
                {
                    status = FailureStatus(cancellationToken);
                    throw;
                }

                if (!advanced)
                {
                    status = InferenceRunStatus.Completed;
                    break;
                }

                reported =
                    stream
                        .Current.Contents.OfType<UsageContent>()
                        .LastOrDefault()
                        ?.Details.TotalTokenCount
                    ?? reported;
                yield return stream.Current;
            }
        }
        finally
        {
            await FinishAsync(runId, status, reported);
        }
    }

    private Task FinishAsync(Guid? runId, InferenceRunStatus status, long? reportedTokens) =>
        runId is { } id
            ? journal!.FinishAsync(organization, id, status, reportedTokens)
            : Task.CompletedTask;

    private static InferenceRunStatus FailureStatus(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? InferenceRunStatus.Cancelled
            : InferenceRunStatus.Failed;
}
