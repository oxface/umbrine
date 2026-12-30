using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class InterviewContentTranscript(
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
        "interview-content",
        1
    );

    public async Task AppendAsync(
        string type,
        string text,
        InterviewContentProposal? proposal,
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
                    ? InterviewContentAuthoringWorkflow.ExecutionRevision
                    : null
            ),
            at,
            cancellationToken
        );
    }

    public Task<InterviewContentMessage[]> ReadAllAsync(CancellationToken cancellationToken) =>
        store.ReadAllAsync<InterviewContentMessage>(
            (id, role, payload, at) => new(id, role, payload.Text, at, payload.Proposal),
            cancellationToken
        );

    private sealed record Payload(
        string Text,
        InterviewContentProposal? Proposal,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
