using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Considerations.Preparation.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class InterviewPreparationTranscript(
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
        "interview-preparation",
        1
    );

    public async Task AppendAsync(
        string type,
        string text,
        InterviewPreparationProposal? proposal,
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
                    ? InterviewPreparationWorkflow.ExecutionRevision
                    : null
            ),
            at,
            cancellationToken
        );
    }

    public Task<InterviewPreparationMessage[]> ReadAllAsync(CancellationToken cancellationToken) =>
        store.ReadAllAsync<InterviewPreparationMessage>(
            (id, role, payload, at) => new(id, role, payload.Text, at, payload.Proposal),
            cancellationToken
        );

    private sealed record Payload(
        string Text,
        InterviewPreparationProposal? Proposal,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
