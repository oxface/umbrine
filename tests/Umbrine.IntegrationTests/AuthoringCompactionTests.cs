using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class AuthoringCompactionTests(FoundationFixture fixture, ITestOutputHelper output)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AuthoringHistory_RestoredConversation_CompactsModelContextAndKeepsVisibleHistory(
        bool openingType
    )
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        string slug;
        Guid conversationId;
        long conversationVersion;
        long recordVersion;
        await using (var setup = fixture.Services(owner, organization))
        {
            if (openingType)
            {
                await setup
                    .GetRequiredService<IBusinessPermissions>()
                    .ChangeAsync(owner, new(OpeningTypePermissions.Maintain, true, 0), Token);
                var record = await setup
                    .GetRequiredService<IOpeningTypesService>()
                    .CreateAsync(Token);
                var conversation = await setup
                    .GetRequiredService<IOpeningTypeConversations>()
                    .GenerateProposalAsync(
                        record.Slug,
                        new(record.Version, "old-request-marker"),
                        Token
                    );
                (slug, recordVersion, conversationId, conversationVersion) = (
                    record.Slug,
                    record.Version,
                    conversation.Id,
                    conversation.Version
                );
            }
            else
            {
                var record = await setup.GetRequiredService<ICriteriaService>().CreateAsync(Token);
                var conversation = await setup
                    .GetRequiredService<ICriterionConversations>()
                    .GenerateProposalAsync(
                        record.Slug,
                        new(
                            record.Version,
                            "old-request-marker",
                            CriterionProposalScope.WholeCriterion
                        ),
                        Token
                    );
                (slug, recordVersion, conversationId, conversationVersion) = (
                    record.Slug,
                    record.Version,
                    conversation.Id,
                    conversation.Version
                );
            }
        }

        // Reconstruct the graph and provider from PostgreSQL between every human turn.
        for (var turn = 1; turn <= 25; turn++)
        {
            await using var scope = fixture.Services(owner, organization);
            conversationVersion = openingType
                ? (
                    await scope
                        .GetRequiredService<IOpeningTypeConversations>()
                        .RefineProposalAsync(
                            slug,
                            conversationId,
                            new(recordVersion, conversationVersion, "refinement-marker-" + turn),
                            Token
                        )
                ).Version
                : (
                    await scope
                        .GetRequiredService<ICriterionConversations>()
                        .RefineProposalAsync(
                            slug,
                            conversationId,
                            new(
                                recordVersion,
                                conversationVersion,
                                "refinement-marker-" + turn,
                                CriterionProposalScope.WholeCriterion
                            ),
                            Token
                        )
                ).Version;

            if (turn == 7)
                Assert.Contains(
                    "old-request-marker",
                    string.Join(
                        "\n",
                        LatestWorkingContext(fixture, openingType).Select(x => x.Text)
                    ),
                    StringComparison.Ordinal
                );
        }

        var modelMessages = LatestWorkingContext(fixture, openingType);
        if (openingType)
        {
            var calls = modelMessages
                .SelectMany(x => x.Contents)
                .OfType<FunctionCallContent>()
                .Select(x => x.CallId)
                .Order(StringComparer.Ordinal)
                .ToArray();
            var results = modelMessages
                .SelectMany(x => x.Contents)
                .OfType<FunctionResultContent>()
                .Select(x => x.CallId)
                .Order(StringComparer.Ordinal)
                .ToArray();
            Assert.NotEmpty(calls);
            Assert.Equal(calls, results);
        }

        var input = string.Join("\n", modelMessages.Select(x => x.Text));
        Assert.DoesNotContain("old-request-marker", input, StringComparison.Ordinal);
        Assert.Contains("refinement-marker-25", input, StringComparison.Ordinal);
        await using var read = fixture.Services(owner, organization);
        var visibleInstructions = openingType
            ? (
                await read.GetRequiredService<IOpeningTypeConversations>()
                    .GetLatestConversationAsync(slug, Token)
            )!
                .Messages.Where(x => x.Role == "user")
                .Select(x => x.Text)
                .ToArray()
            : (
                await read.GetRequiredService<ICriterionConversations>()
                    .GetLatestConversationAsync(slug, Token)
            )!
                .Messages.Where(x => x.Role == "user")
                .Select(x => x.Text)
                .ToArray();
        Assert.Equal(26, visibleInstructions.Length);
        Assert.Equal("old-request-marker", visibleInstructions[0]);
        Assert.Equal("refinement-marker-25", visibleInstructions[^1]);
        var largestCheckpoint =
            await read.GetRequiredService<Umbrine.Hiring.Persistence.HiringDbContext>()
                .Set<AgentCheckpoint>()
                .MaxAsync(x => x.Payload.Length, Token);
        output.WriteLine($"Largest checkpoint: {largestCheckpoint} JSON characters");
        Assert.InRange(largestCheckpoint, 1, 512 * 1024);
    }

    private static ChatMessage[] LatestWorkingContext(
        FoundationFixture fixture,
        bool openingType
    ) =>
        fixture.InferenceClients.Requests.Last(messages =>
            !openingType
            || messages
                .Last(x => x.Role == ChatRole.User)
                .Text.Contains("\"backgroundNotes\":", StringComparison.Ordinal)
        );
}
