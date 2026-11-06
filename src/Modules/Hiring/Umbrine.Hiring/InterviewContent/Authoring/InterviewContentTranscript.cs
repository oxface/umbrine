using System.Text.Json;
using Gloaming.Conversations.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class InterviewContentTranscript(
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
        InterviewContentProposal? proposal,
        DateTimeOffset at,
        CancellationToken cancellationToken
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
                    type is "instruction" or "proposal"
                        ? InterviewContentAuthoringWorkflow.ExecutionRevision
                        : null
                ),
                JsonSerializerOptions.Web
            ),
            at,
            cancellationToken
        );
    }

    public async Task<InterviewContentMessage[]> ReadAllAsync(CancellationToken cancellationToken)
    {
        var messages = new List<InterviewContentMessage>();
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
                    ?? throw new InvalidOperationException(
                        "Missing interview-content transcript payload."
                    );
                messages.Add(
                    new(
                        entry.Id,
                        entry.Type == "instruction" ? "user"
                            : entry.Type == "proposal" ? "assistant"
                            : "activity",
                        payload.Text,
                        entry.OccurredAt,
                        payload.Proposal
                    )
                );
            }

            cursor = page[^1].Sequence;
        }
    }

    private static void Validate(string type, int version)
    {
        if (version != 1 || type is not ("instruction" or "proposal" or "activity"))
            throw new InvalidOperationException("Unsupported interview-content transcript entry.");
    }

    private sealed record Payload(
        string Text,
        InterviewContentProposal? Proposal,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
