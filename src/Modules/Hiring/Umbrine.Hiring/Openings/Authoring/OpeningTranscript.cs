using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class OpeningTranscript(
    HiringDbContext database,
    IDbContextFactory<HiringDbContext> contexts,
    string partitionKey,
    string conversationKey
)
{
    private readonly AuthoringTranscript<Payload> store = new(
        database,
        contexts,
        partitionKey,
        conversationKey,
        "opening",
        1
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
        await store.AppendAsync(
            type,
            new Payload(
                text,
                proposal,
                source,
                type is "instruction" or "proposal"
                    ? OpeningAuthoringWorkflow.ExecutionRevision
                    : null
            ),
            at,
            cancellationToken
        );
    }

    /// <summary>Reads every visible entry in sequence order, following the store's bounded page cursor.</summary>
    public Task<OpeningConversationMessage[]> ReadAllAsync(CancellationToken cancellationToken) =>
        store.ReadAllAsync<OpeningConversationMessage>(
            (id, role, payload, at) =>
                new(id, role, payload.Text, at, payload.Proposal, payload.Source),
            cancellationToken
        );

    private sealed record Payload(
        string Text,
        OpeningProposal? Proposal,
        OpeningSource? Source,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
