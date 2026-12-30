using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings.Blueprints.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class OpeningBlueprintTranscript(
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
        "opening-blueprint",
        1
    );

    public async Task AppendAsync(
        string type,
        string text,
        OpeningBlueprintContent? proposal,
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
                    ? OpeningBlueprintWorkflow.ExecutionRevision
                    : null
            ),
            at,
            cancellationToken
        );
    }

    public Task<OpeningBlueprintMessage[]> ReadAllAsync(CancellationToken cancellationToken) =>
        store.ReadAllAsync<OpeningBlueprintMessage>(
            (id, role, payload, at) => new(id, role, payload.Text, at, payload.Proposal),
            cancellationToken
        );

    private sealed record Payload(
        string Text,
        OpeningBlueprintContent? Proposal,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
