using System.Text.Json;
using Gloaming.Conversations.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class OpeningTranscript(
    HiringDbContext database,
    string partitionKey,
    string conversationKey
)
{
    private readonly EfConversationTranscript<HiringDbContext> store = new(
        database,
        partitionKey,
        conversationKey
    );

    public async Task AppendAsync(
        string type,
        string text,
        OpeningProposal? proposal,
        DateTimeOffset at,
        CancellationToken cancellationToken,
        OpeningSource? source = null
    )
    {
        Validate(type, 1);
        await store.AppendAsync(
            Guid.CreateVersion7(at),
            type,
            1,
            JsonSerializer.SerializeToElement(
                new Payload(
                    text,
                    proposal,
                    source,
                    type is "instruction" or "proposal"
                        ? OpeningAuthoringWorkflow.ExecutionRevision
                        : null
                ),
                JsonSerializerOptions.Web
            ),
            at,
            cancellationToken
        );
    }

    /// <summary>Reads every visible entry in sequence order, following the store's bounded page cursor.</summary>
    public async Task<OpeningConversationMessage[]> ReadAllAsync(
        CancellationToken cancellationToken
    )
    {
        var messages = new List<OpeningConversationMessage>();
        long cursor = 0;
        while (true)
        {
            var page = await store.ReadAsync(cursor, cancellationToken: cancellationToken);
            if (page.Count == 0)
                return messages.ToArray();

            foreach (var entry in page)
            {
                Validate(entry.Type, entry.SchemaVersion);
                var payload =
                    JsonSerializer.Deserialize<Payload>(entry.Payload, JsonSerializerOptions.Web)
                    ?? throw new InvalidOperationException("Missing opening transcript payload.");
                messages.Add(
                    new(
                        entry.Id,
                        entry.Type == "instruction" ? "user"
                            : entry.Type == "proposal" ? "assistant"
                            : "activity",
                        payload.Text,
                        entry.OccurredAt,
                        payload.Proposal,
                        payload.Source
                    )
                );
            }

            cursor = page[^1].Sequence;
        }
    }

    private static void Validate(string type, int version)
    {
        if (version != 1 || type is not ("instruction" or "proposal" or "activity"))
            throw new InvalidOperationException("Unsupported opening transcript entry.");
    }

    private sealed record Payload(
        string Text,
        OpeningProposal? Proposal,
        OpeningSource? Source,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
