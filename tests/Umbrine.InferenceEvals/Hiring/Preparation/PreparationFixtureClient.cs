using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Considerations.Preparation;

namespace Umbrine.InferenceEvals.Hiring.Preparation;

// Deterministic transport exercises the real native tool and structured-result path without inference.
internal sealed class PreparationFixtureClient(InterviewPreparationProposal proposal) : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        var turn = messages
            .SkipWhile(x => x != messages.Last(m => m.Role == ChatRole.User))
            .ToArray();
        var completed = turn.SelectMany(x => x.Contents)
            .OfType<FunctionResultContent>()
            .Select(x => x.CallId)
            .ToHashSet();
        List<AIContent> calls = [];
        foreach (var section in proposal.Sections)
        {
            foreach (var person in section.ParticipantIds)
            {
                var id = $"search-{section.SectionKey}-{person}";
                if (!completed.Contains(id))
                    calls.Add(
                        new FunctionCallContent(
                            id,
                            "SearchPreparationMaterials",
                            new Dictionary<string, object?>
                            {
                                ["sectionKey"] = section.SectionKey,
                                ["personId"] = person,
                                ["query"] = "",
                                ["pageIndex"] = 0,
                            }
                        )
                    );
            }
        }

        if (calls.Count == 0)
            foreach (
                var material in proposal
                    .Sections.SelectMany(x => x.Materials)
                    .DistinctBy(x => (x.Slug, x.Revision))
            )
            {
                var id = $"read-{material.Slug}-{material.Revision}";
                if (!completed.Contains(id))
                    calls.Add(
                        new FunctionCallContent(
                            id,
                            "ReadPreparationMaterial",
                            new Dictionary<string, object?>
                            {
                                ["slug"] = material.Slug,
                                ["revision"] = material.Revision,
                            }
                        )
                    );
            }

        return Task.FromResult(
            new ChatResponse(
                calls.Count > 0
                    ? new ChatMessage(ChatRole.Assistant, calls)
                    : new ChatMessage(
                        ChatRole.Assistant,
                        JsonSerializer.Serialize(proposal, JsonSerializerOptions.Web)
                    )
            )
            {
                ModelId = "offline-fixture",
                FinishReason = calls.Count > 0 ? ChatFinishReason.ToolCalls : ChatFinishReason.Stop,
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

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
