using System.Text.Json;
using Gloaming.Conversations.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth.ObjectiveAssistance;

/// <summary>Growth's private visible payloads, in the caller's locked conversation transaction.</summary>
/// <remarks>Append saves tracked changes and then the entry, without committing. Native stores own sequence and append-only enforcement.</remarks>
internal sealed class ObjectiveAssistanceTranscript(
    GrowthDbContext db,
    IDbContextFactory<GrowthDbContext> contexts,
    ObjectiveAssistanceConversationRow row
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
        ObjectiveAssistanceProposal? proposal,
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
                    ObjectiveAssistanceAgent.PromptVersion
                ),
                JsonSerializerOptions.Web
            ),
            at,
            cancellationToken
        );
    }

    internal async Task<ObjectiveAssistanceMessage[]> ReadAsync(CancellationToken cancellationToken)
    {
        var messages = new List<ObjectiveAssistanceMessage>();
        long cursor = 0;
        while (true)
        {
            var page = await store.ReadAsync(cursor, cancellationToken: cancellationToken);
            if (page.Count == 0)
                return messages.ToArray();
            foreach (var entry in page)
            {
                var payload = ReadPayload(entry);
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

    /// <summary>Reads the revision of the proposal selected by the locked conversation.</summary>
    /// <remarks>
    /// Successful turns append a proposal with the selected head; failed turns append only instruction and activity.
    /// Missing provenance blocks attachment.
    /// </remarks>
    internal async Task<string> GetRequiredProposalPromptVersionAsync(
        CancellationToken cancellationToken
    )
    {
        ConversationEntry? proposal = null;
        long cursor = 0;
        while (true)
        {
            var page = await store.ReadAsync(cursor, cancellationToken: cancellationToken);
            if (page.Count == 0)
                break;
            proposal = page.LastOrDefault(entry => entry.Type == "proposal") ?? proposal;
            cursor = page[^1].Sequence;
        }

        var version = proposal is null ? null : ReadPayload(proposal).PromptVersion;
        return !string.IsNullOrWhiteSpace(version)
            ? version
            : throw new InvalidOperationException("Missing execution provenance.");
    }

    private static Payload ReadPayload(ConversationEntry entry)
    {
        if (
            entry.SchemaVersion != 1
            || entry.Type is not ("instruction" or "proposal" or "activity")
        )
            throw new InvalidOperationException("Unknown Growth transcript payload.");
        return JsonSerializer.Deserialize<Payload>(entry.Payload, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("Missing Growth transcript payload.");
    }

    private sealed record Payload(
        string Text,
        ObjectiveAssistanceProposal? Proposal,
        string Model,
        string Deployment,
        string PromptVersion
    );
}
