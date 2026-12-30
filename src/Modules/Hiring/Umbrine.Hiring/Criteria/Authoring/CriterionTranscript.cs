using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Criteria.Authoring;

// Hiring owns visible payload admission and projection; Gloaming owns ordered storage.
internal sealed class CriterionTranscript(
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
        "criterion",
        1
    );

    public async Task AppendAsync(
        string type,
        string text,
        CriterionDraft? proposal,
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
                    ? CriterionAuthoringWorkflow.ExecutionRevision
                    : null
            ),
            at,
            cancellationToken
        );
    }

    public Task<ConversationMessage[]> ReadAllAsync(CancellationToken cancellationToken) =>
        store.ReadAllAsync<ConversationMessage>(
            (id, role, payload, at) => new(id, role, payload.Text, at, payload.Proposal),
            cancellationToken
        );

    private sealed record Payload(
        string Text,
        CriterionDraft? Proposal,
        AuthoringExecutionRevision? ExecutionRevision = null
    );
}
