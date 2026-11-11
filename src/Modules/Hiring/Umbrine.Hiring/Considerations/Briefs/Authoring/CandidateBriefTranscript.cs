using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Considerations.Briefs.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class CandidateBriefTranscript(
    HiringDbContext database,
    string partitionKey,
    string conversationKey
)
{
    private readonly AuthoringTranscript<Payload> store = new(
        database,
        partitionKey,
        conversationKey,
        "candidate-brief",
        3
    );

    public async Task AppendAsync(
        string type,
        string text,
        CandidateBriefContent? proposal,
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
                    ? CandidateBriefWorkflow.ExecutionRevision
                    : null
            ),
            at,
            cancellationToken
        );
    }

    public Task<CandidateBriefMessage[]> ReadAllAsync(CancellationToken cancellationToken) =>
        store.ReadAllAsync<CandidateBriefMessage>(
            (id, role, payload, at) => new(id, role, payload.Text, at, payload.Proposal),
            cancellationToken
        );

    private sealed record Payload(
        string Text,
        CandidateBriefContent? Proposal,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
