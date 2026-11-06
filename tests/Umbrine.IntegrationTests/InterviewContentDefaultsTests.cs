using Microsoft.Extensions.DependencyInjection;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewContentDefaultsTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task InterviewContentConversation_EmptyInitialInstruction_UsesSavedContextAndRequiresExplicitRefinement(
        string instruction
    )
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversations = scope.GetRequiredService<IInterviewContentConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.Item.Slug,
            new(data.Item.Version, instruction),
            Token
        );
        Assert.Equal("review", conversation.Status);
        Assert.NotNull(conversation.Proposal);
        Assert.Contains(
            data.Criterion.Slug,
            conversation.Proposal.Criteria.Select(x => x.CriterionSlug)
        );
        var message = Assert.Single(conversation.Messages, x => x.Role == "user");
        Assert.Contains("saved content", message.Text);
        Assert.Equal(
            data.Item.Version,
            (
                await scope
                    .GetRequiredService<IInterviewContentService>()
                    .GetAsync(data.Item.Slug, Token)
            ).Version
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            conversations.RefineProposalAsync(
                data.Item.Slug,
                conversation.Id,
                new(data.Item.Version, conversation.Version, ""),
                Token
            )
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task InterviewContentBatch_EmptyInitialInstruction_UsesSelectedScopeAndRequiresExplicitRefinement(
        string instruction
    )
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var batches = scope.GetRequiredService<IInterviewContentBatches>();
        var batch = await batches.GenerateAsync(
            new(
                data.Criterion.Slug,
                1,
                InterviewContentKind.Question,
                2,
                "Saved authoring notes",
                instruction
            ),
            Token
        );
        Assert.Equal("review", batch.Status);
        Assert.Equal(2, batch.Proposal!.Items.Count);
        Assert.Empty(batch.CreatedDrafts);
        var message = Assert.Single(batch.Messages, x => x.Role == "user");
        Assert.Contains("selected criterion rubric", message.Text);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            batches.RefineAsync(batch.Id, new(batch.Version, ""), Token)
        );
    }
}
