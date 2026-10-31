using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria.Authoring;

namespace Umbrine.IntegrationTests;

public sealed class CriterionTestClients : IHiringChatClientFactory
{
    private int calls;
    public System.Collections.Concurrent.ConcurrentQueue<string?> Models { get; } = new();
    public System.Collections.Concurrent.ConcurrentQueue<ChatMessage[]> Requests { get; } = new();
    public int Calls => Volatile.Read(ref calls);
    public bool IsAvailable => true;
    public Func<CancellationToken, Task>? BeforeResponse { get; set; }

    public Func<
        Umbrine.Hiring.Contracts.OpeningTypes.OpeningTypeProposal,
        Umbrine.Hiring.Contracts.OpeningTypes.OpeningTypeProposal
    >? TransformOpeningTypeProposal { get; set; }

    public IChatClient Create(string model) => new Client(this);

    private sealed class Client(CriterionTestClients owner) : IChatClient
    {
        public async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            Interlocked.Increment(ref owner.calls);
            owner.Models.Enqueue(options?.ModelId);
            owner.Requests.Enqueue(messages.ToArray());
            if (owner.BeforeResponse is { } before)
                await before(cancellationToken);
            if (options?.Tools?.Count > 0)
            {
                var response = Umbrine.Server.Testing.OpeningTypeFixtureResponses.Respond(messages);
                if (
                    response.FinishReason == ChatFinishReason.Stop
                    && owner.TransformOpeningTypeProposal is { } transform
                )
                {
                    var proposal =
                        JsonSerializer.Deserialize<Umbrine.Hiring.Contracts.OpeningTypes.OpeningTypeProposal>(
                            response.Text,
                            JsonSerializerOptions.Web
                        )!;
                    return new(
                        new ChatMessage(
                            ChatRole.Assistant,
                            JsonSerializer.Serialize(transform(proposal), JsonSerializerOptions.Web)
                        )
                    )
                    {
                        FinishReason = ChatFinishReason.Stop,
                    };
                }

                return response;
            }

            var input = JsonSerializer.Deserialize<CriterionDraftInput>(
                messages.Last(x => x.Role == ChatRole.User).Text,
                JsonSerializerOptions.Web
            )!;
            var draft = new CriterionDraft(
                "Proposed name",
                input.Feedback.Contains("error", StringComparison.OrdinalIgnoreCase)
                    ? "HTTP APIs with error handling."
                    : "HTTP API design.",
                input
                    .RatingScale!.Select(x => new RubricLevelDraft(
                        x.Key,
                        x.Label,
                        "Observable " + x.Label + " behavior."
                    ))
                    .ToArray()
            );
            if (input.CurrentDraft is { } current)
                draft = input.Scope switch
                {
                    CriterionProposalScope.Description => current with
                    {
                        Description = draft.Description,
                    },
                    CriterionProposalScope.Rubric => current with { Levels = draft.Levels },
                    _ => draft,
                };
            return new ChatResponse(
                new ChatMessage(
                    ChatRole.Assistant,
                    JsonSerializer.Serialize(draft, JsonSerializerOptions.Web)
                )
            )
            {
                FinishReason = ChatFinishReason.Stop,
            };
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default
        )
        {
            foreach (
                var update in (
                    await GetResponseAsync(messages, options, cancellationToken)
                ).ToChatResponseUpdates()
            )
                yield return update;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceKey is null && serviceType == typeof(ChatClientMetadata)
                ? new ChatClientMetadata("fixture", defaultModelId: "fixture-deployment")
                : null;

        public void Dispose() { }
    }
}
