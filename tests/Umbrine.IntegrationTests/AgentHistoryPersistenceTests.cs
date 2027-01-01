using System.Runtime.CompilerServices;
using System.Text.Json;
using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Microsoft.Agents.AI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class AgentHistoryPersistenceTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HiringDbContext_AgentRecords_RejectsForeignWritesAndRetainedMutation(
        bool asynchronous
    )
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(Token);
        var foreign = Guid.NewGuid().ToString("D");
        object[] records =
        [
            new AgentCheckpoint
            {
                PartitionKey = foreign,
                ConversationKey = "guard",
                SessionId = "session",
                CheckpointId = "head",
                Payload = "{}",
            },
            new AgentHistorySnapshot
            {
                PartitionKey = foreign,
                ConversationKey = "guard",
                AgentKey = "agent",
                SessionKey = "session",
                Id = "head",
                Messages = "[]",
            },
            new ConversationEntry
            {
                PartitionKey = foreign,
                ConversationKey = "guard",
                Id = Guid.NewGuid(),
                Type = "example",
                SchemaVersion = 1,
                Payload = "{}",
            },
        ];
        foreach (var record in records)
        {
            db.Add(record);
            await Assert.ThrowsAsync<InvalidOperationException>(Save);
            db.ChangeTracker.Clear();
            db.Attach(record);
            db.Entry(record).State = EntityState.Deleted;
            await Assert.ThrowsAsync<InvalidOperationException>(Save);
            db.ChangeTracker.Clear();
        }

        Task Save() =>
            asynchronous ? db.SaveChangesAsync(Token) : Task.FromResult(db.SaveChanges());
    }

    [Fact]
    public async Task EfHistory_RestoringEarlierSession_ExcludesLaterContextAndCreatesIndependentBranch()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        var conversation = Guid.NewGuid().ToString("D");
        JsonElement earlier;
        var client = new RecordingClient();
        await using (var scope = fixture.Services(owner, organization))
        {
            var db = scope.GetRequiredService<HiringDbContext>();
            var agent = Agent(scope, organization, conversation, client);
            var session = await agent.CreateSessionAsync(Token);
            await using var tx = await db.Database.BeginTransactionAsync(Token);
            await agent.RunAsync("original-context-marker", session, cancellationToken: Token);
            earlier = await agent.SerializeSessionAsync(session, cancellationToken: Token);
            Assert.DoesNotContain(
                "original-context-marker",
                earlier.GetRawText(),
                StringComparison.Ordinal
            );
            await agent.RunAsync("later-context-marker", session, cancellationToken: Token);
            await tx.CommitAsync(Token);
        }

        await using (var scope = fixture.Services(owner, organization))
        {
            var db = scope.GetRequiredService<HiringDbContext>();
            var agent = Agent(scope, organization, conversation, client);
            var restored = await agent.DeserializeSessionAsync(earlier, cancellationToken: Token);
            await using var tx = await db.Database.BeginTransactionAsync(Token);
            await agent.RunAsync("branch-marker", restored, cancellationToken: Token);
            await tx.CommitAsync(Token);
            Assert.Contains(
                "original-context-marker",
                client.Inputs.Last(),
                StringComparison.Ordinal
            );
            Assert.DoesNotContain(
                "later-context-marker",
                client.Inputs.Last(),
                StringComparison.Ordinal
            );
            Assert.Equal(
                3,
                await db.Set<AgentHistorySnapshot>()
                    .CountAsync(x => x.ConversationKey == conversation, Token)
            );
        }

        var (other, foreignOrganization) = await new HiringCriteriaTests(fixture).Organization();
        await using var foreign = fixture.Services(other, foreignOrganization);
        var denied = Agent(foreign, foreignOrganization, conversation, client);
        var foreignSession = await denied.DeserializeSessionAsync(
            earlier,
            cancellationToken: Token
        );
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            denied.RunAsync("denied", foreignSession, cancellationToken: Token)
        );
    }

    [Fact]
    public async Task AgentPersistence_RolledBackTurn_CommitsNeitherContextCheckpointNorTranscript()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        var conversation = Guid.NewGuid().ToString("D");
        await using (var scope = fixture.Services(owner, organization))
        {
            var db = scope.GetRequiredService<HiringDbContext>();
            await using var tx = await db.Database.BeginTransactionAsync(Token);
            var agent = Agent(scope, organization, conversation, new RecordingClient());
            await agent.RunAsync(
                "uncommitted",
                await agent.CreateSessionAsync(Token),
                cancellationToken: Token
            );
            await new EfConversationTranscript<HiringDbContext>(
                db,
                scope.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
                organization.ToString("D"),
                conversation
            ).AppendAsync(
                Guid.NewGuid(),
                "example",
                1,
                JsonSerializer.SerializeToElement(new { text = "uncommitted" }),
                DateTimeOffset.UtcNow,
                Token
            );
            using var json = JsonDocument.Parse("{\"z\":1,\"$type\":\"opaque\"}");
            await new EfCheckpointStore<HiringDbContext>(
                db,
                scope.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
                organization.ToString("D"),
                conversation,
                cancellationToken: Token
            ).CreateCheckpointAsync("session", json.RootElement);
            await tx.RollbackAsync(Token);
        }

        await using var fresh = fixture.Services(owner, organization);
        var context = fresh.GetRequiredService<HiringDbContext>();
        Assert.Empty(
            await context
                .Set<AgentHistorySnapshot>()
                .Where(x => x.ConversationKey == conversation)
                .ToArrayAsync(Token)
        );
        Assert.Empty(
            await context
                .Set<AgentCheckpoint>()
                .Where(x => x.ConversationKey == conversation)
                .ToArrayAsync(Token)
        );
        Assert.Empty(
            await new EfConversationTranscript<HiringDbContext>(
                context,
                fresh.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
                organization.ToString("D"),
                conversation
            ).ReadAsync(cancellationToken: Token)
        );
    }

    private static ChatClientAgent Agent(
        IServiceProvider services,
        Guid organization,
        string conversation,
        IChatClient client
    ) =>
        new(
            client,
            new ChatClientAgentOptions
            {
                ChatHistoryProvider = new EfChatHistoryProvider<HiringDbContext>(
                    services.GetRequiredService<HiringDbContext>(),
                    services.GetRequiredService<IDbContextFactory<HiringDbContext>>(),
                    organization.ToString("D"),
                    conversation,
                    "example-agent"
                ),
            }
        );

    private sealed class RecordingClient : IChatClient
    {
        public List<string> Inputs { get; } = [];

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            Inputs.Add(string.Join("\n", messages.Select(x => x.Text)));
            return Task.FromResult(
                new ChatResponse(new ChatMessage(ChatRole.Assistant, "Visible response"))
                {
                    FinishReason = ChatFinishReason.Stop,
                }
            );
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default
        )
        {
            foreach (
                var update in (
                    await GetResponseAsync(messages, options, cancellationToken)
                ).ToChatResponseUpdates()
            )
                yield return update;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }
}
