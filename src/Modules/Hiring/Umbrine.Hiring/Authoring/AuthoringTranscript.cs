using System.Text.Json;
using Gloaming.Conversations.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Authoring;

/// <summary>Persists and reads Hiring's ordered, versioned visible transcript payloads.</summary>
/// <remarks>The caller supplies an admitted tenant/conversation, owns an open database transaction
/// and serializes conversation writes. Append saves all tracked changes and then the entry,
/// without committing the transaction. Reads follow the store's bounded sequence cursor.
/// This module never authorizes a conversation, advances a workflow or rewrites retained entries.
/// Feature adapters keep their existing payload contracts, schema versions and generation provenance.</remarks>
internal sealed class AuthoringTranscript<TPayload>(
    HiringDbContext database,
    IDbContextFactory<HiringDbContext> contexts,
    string partitionKey,
    string conversationKey,
    string subject,
    int schemaVersion
)
    where TPayload : class
{
    private readonly EfConversationTranscript<HiringDbContext> store = new(
        database,
        contexts,
        partitionKey,
        conversationKey
    );

    internal async Task AppendAsync(
        string type,
        TPayload payload,
        DateTimeOffset at,
        CancellationToken cancellationToken
    )
    {
        Validate(type, schemaVersion);
        await database.SaveChangesAsync(cancellationToken);
        await store.AppendAsync(
            Guid.CreateVersion7(at),
            type,
            schemaVersion,
            JsonSerializer.SerializeToElement(payload, JsonSerializerOptions.Web),
            at,
            cancellationToken
        );
    }

    internal async Task<TMessage[]> ReadAllAsync<TMessage>(
        Func<Guid, string, TPayload, DateTimeOffset, TMessage> project,
        CancellationToken cancellationToken
    )
    {
        var messages = new List<TMessage>();
        long cursor = 0;
        while (true)
        {
            var page = await store.ReadAsync(cursor, cancellationToken: cancellationToken);
            if (page.Count == 0)
                return messages.ToArray();

            foreach (var entry in page)
            {
                Validate(entry.Type, entry.SchemaVersion);
                var payload = JsonSerializer.Deserialize<TPayload>(
                    entry.Payload,
                    JsonSerializerOptions.Web
                ) ?? throw new InvalidOperationException($"Missing {subject} transcript payload.");
                var role = entry.Type switch
                {
                    "instruction" => "user",
                    "proposal" => "assistant",
                    _ => "activity",
                };
                messages.Add(project(entry.Id, role, payload, entry.OccurredAt));
            }

            cursor = page[^1].Sequence;
        }
    }

    private void Validate(string type, int version)
    {
        if (version != schemaVersion || type is not ("instruction" or "proposal" or "activity"))
            throw new InvalidOperationException($"Unsupported {subject} transcript entry.");
    }
}
