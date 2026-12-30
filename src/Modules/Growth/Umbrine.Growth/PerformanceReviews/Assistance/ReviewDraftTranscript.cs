using System.Text.Json;
using Gloaming.Conversations.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.PerformanceReviews.Assistance;

/// <summary>Growth's private visible payloads, in the caller's locked conversation transaction.</summary>
/// <remarks>Append saves tracked changes and then the entry, without committing. Native stores own sequence and append-only enforcement.</remarks>
internal sealed class ReviewDraftTranscript(
    GrowthDbContext db,
    IDbContextFactory<GrowthDbContext> contexts,
    ReviewDraftConversationRow row
)
{
    private readonly EfConversationTranscript<GrowthDbContext> store = new(
        db,
        contexts,
        db.RequiredOrganizationKey,
        row.Id.ToString("D")
    );

    internal async Task AppendAsync(
        string type,
        string text,
        ReviewDraftProposal? proposal,
        DateTimeOffset at,
        CancellationToken cancellationToken
    )
    {
        await db.SaveChangesAsync(cancellationToken);
        await store.AppendAsync(
            Guid.CreateVersion7(at),
            type,
            1,
            JsonSerializer.SerializeToElement(
                new Payload(
                    text,
                    proposal,
                    row.Model,
                    row.Deployment,
                    ReviewDraftAgent.PromptVersion
                ),
                JsonSerializerOptions.Web
            ),
            at,
            cancellationToken
        );
    }

    internal async Task<ReviewAssistantMessage[]> ReadAsync(CancellationToken cancellationToken)
    {
        var messages = new List<ReviewAssistantMessage>();
        long cursor = 0;
        while (true)
        {
            var page = await store.ReadAsync(cursor, cancellationToken: cancellationToken);
            if (page.Count == 0)
                return messages.ToArray();
            foreach (var entry in page)
            {
                if (
                    entry.SchemaVersion != 1
                    || entry.Type is not ("instruction" or "proposal" or "activity")
                )
                    throw new InvalidOperationException("Unknown Growth transcript payload.");
                var payload = JsonSerializer.Deserialize<Payload>(
                    entry.Payload,
                    JsonSerializerOptions.Web
                ) ?? throw new InvalidOperationException("Missing Growth transcript payload.");
                messages.Add(
                    new(
                        entry.Id,
                        entry.Type == "instruction" ? "user"
                            : entry.Type == "proposal" ? "assistant"
                            : "activity",
                        payload.Text,
                        payload.Proposal,
                        entry.OccurredAt
                    )
                );
            }

            cursor = page[^1].Sequence;
        }
    }

    internal async Task<string> LastProposalPromptVersionAsync(CancellationToken cancellationToken)
    {
        string? version = null;
        long cursor = 0;
        while (true)
        {
            var page = await store.ReadAsync(cursor, cancellationToken: cancellationToken);
            if (page.Count == 0)
                return version
                    ?? throw new InvalidOperationException("Missing execution provenance.");
            foreach (var entry in page.Where(x => x.Type == "proposal"))
                version = JsonSerializer
                    .Deserialize<Payload>(entry.Payload, JsonSerializerOptions.Web)!
                    .PromptVersion;
            cursor = page[^1].Sequence;
        }
    }

    private sealed record Payload(
        string Text,
        ReviewDraftProposal? Proposal,
        string Model,
        string Deployment,
        string PromptVersion
    );
}
