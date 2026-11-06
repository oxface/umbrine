using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewContentDiscardTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task InterviewContentBatch_ChangedSources_CanDiscardWithoutRefiningOrApplying(
        bool unavailableWorkflow,
        bool missingCheckpoint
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
                "",
                "Draft two questions."
            ),
            Token
        );
        await scope
            .GetRequiredService<IInterviewContentExclusions>()
            .ExcludeAsync(data.Item.Slug, new(data.Item.Version, "Prefer other questions."), Token);
        if (unavailableWorkflow)
            await scope
                .GetRequiredService<HiringDbContext>()
                .Database.ExecuteSqlInterpolatedAsync(
                    $"""UPDATE hiring.interview_content_batches SET "WorkflowVersion" = 'interview-content-batch-v1' WHERE "OrganizationId" = {data.Organization} AND "Id" = {batch.Id}""",
                    Token
                );
        if (missingCheckpoint)
            await scope
                .GetRequiredService<HiringDbContext>()
                .Database.ExecuteSqlInterpolatedAsync(
                    $"""UPDATE hiring.interview_content_batches SET "CheckpointId" = NULL WHERE "OrganizationId" = {data.Organization} AND "Id" = {batch.Id}""",
                    Token
                );
        var calls = fixture.InferenceClients.Calls;
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        batches = fresh.GetRequiredService<IInterviewContentBatches>();
        Assert.True((await batches.GetAsync(batch.Id, Token)).IsStale);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            batches.DiscardAsync(batch.Id, new(batch.Version - 1), Token)
        );
        var discarded = await batches.DiscardAsync(batch.Id, new(batch.Version), Token);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            batches.DiscardAsync(batch.Id, new(discarded.Version), Token)
        );
        Assert.Equal(batch.Proposal!.Items.Count, discarded.Proposal!.Items.Count);
        Assert.Equal("discarded", discarded.Status);
        Assert.Empty(discarded.CreatedDrafts);
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.Equal(
            data.Item.Version,
            (
                await fresh
                    .GetRequiredService<IInterviewContentService>()
                    .GetAsync(data.Item.Slug, Token)
            ).Version
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewContentConversation_ChangedDraft_CanDiscardWithoutLosingHumanEdits(
        bool missingCheckpoint
    )
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversations = scope.GetRequiredService<IInterviewContentConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.Item.Slug,
            new(data.Item.Version, "Draft an exercise."),
            Token
        );
        var content = scope.GetRequiredService<IInterviewContentService>();
        var saved = await content.SaveDraftAsync(
            data.Item.Slug,
            new(
                data.Item.Draft!.Content with
                {
                    Text = data.Item.Draft.Content.Text with { Name = "Preserve my manual title" },
                },
                "Changed notes",
                data.Item.Version
            ),
            Token
        );
        if (missingCheckpoint)
            await scope
                .GetRequiredService<HiringDbContext>()
                .Database.ExecuteSqlInterpolatedAsync(
                    $"""UPDATE hiring.interview_content_conversations SET "CheckpointId" = NULL WHERE "OrganizationId" = {data.Organization} AND "Id" = {conversation.Id}""",
                    Token
                );
        var calls = fixture.InferenceClients.Calls;
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        conversations = fresh.GetRequiredService<IInterviewContentConversations>();
        Assert.True(
            (await conversations.GetLatestConversationAsync(data.Item.Slug, Token))!.IsStale
        );
        var discarded = await conversations.DiscardProposalAsync(
            saved.Slug,
            conversation.Id,
            new(conversation.Version),
            Token
        );
        Assert.Equal("discarded", discarded.Status);
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        var retained = await fresh
            .GetRequiredService<IInterviewContentService>()
            .GetAsync(saved.Slug, Token);
        Assert.Equal(saved.Version, retained.Version);
        Assert.Equal("Preserve my manual title", retained.Draft!.Content.Text.Name);
    }
}
