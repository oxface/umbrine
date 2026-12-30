using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.OpeningTypes.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class OpeningTypeTranscript(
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
        "opening type",
        1
    );

    public async Task AppendAsync(
        string type,
        string text,
        OpeningTypeProposal? proposal,
        DateTimeOffset at,
        CancellationToken cancellationToken
    )
    {
        await store.AppendAsync(
            type,
            new Payload(
                text,
                proposal,
                type is "instruction" or "proposal"
                    ? OpeningTypeAuthoringWorkflow.ExecutionRevision
                    : null
            ),
            at,
            cancellationToken
        );
    }

    /// <summary>Reads every visible entry in sequence order, following the store's bounded page cursor.</summary>
    public Task<OpeningTypeConversationMessage[]> ReadAllAsync(
        CancellationToken cancellationToken
    ) =>
        store.ReadAllAsync<OpeningTypeConversationMessage>(
            (id, role, payload, at) => new(id, role, payload.Text, at, payload.Proposal),
            cancellationToken
        );

    private sealed record Payload(
        string Text,
        OpeningTypeProposal? Proposal,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
