using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent.BatchAuthoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class InterviewContentBatchTranscript(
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
        InterviewContentBatchProposal? proposal,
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
                    ? InterviewContentBatchWorkflow.ExecutionRevision
                    : null
            ),
            at,
            cancellationToken
        );
    }

    public Task<InterviewContentBatchMessage[]> ReadAllAsync(CancellationToken cancellationToken) =>
        store.ReadAllAsync<InterviewContentBatchMessage>(
            (id, role, payload, at) => new(id, role, payload.Text, at, payload.Proposal),
            cancellationToken
        );

    private sealed record Payload(
        string Text,
        InterviewContentBatchProposal? Proposal,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
