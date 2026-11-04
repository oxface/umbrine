using Microsoft.Extensions.DependencyInjection;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewContentMetadataTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InterviewContent_MissingOptionalJsonMetadata_ReadsDraftAndExclusion()
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await scope
            .GetRequiredService<IInterviewContentExclusions>()
            .ExcludeAsync(data.Item.Slug, new(data.Item.Version, "Prefer another question"), Token);
        await using (var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                """
                UPDATE hiring.interview_content_revisions
                SET "ContentJson" = jsonb_set("ContentJson", '{Text}',
                    ("ContentJson"->'Text') - 'EstimatedMinutes' - 'TechnologyContext' - 'TechnologyKeys')
                WHERE "ItemId" = @id;
                UPDATE hiring.interview_content_exclusions
                SET "ContentJson" = jsonb_set("ContentJson", '{Text}',
                    ("ContentJson"->'Text') - 'EstimatedMinutes' - 'TechnologyContext' - 'TechnologyKeys')
                WHERE "ItemId" = @id;
                """,
                connection
            );
            command.Parameters.AddWithValue("id", data.Item.Id);
            Assert.Equal(2, await command.ExecuteNonQueryAsync(Token));
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var restored = await fresh
            .GetRequiredService<IInterviewContentService>()
            .GetAsync(data.Item.Slug, Token);
        Assert.Null(restored.Draft!.Content.Text.EstimatedMinutes);
        Assert.Null(restored.Draft.Content.Text.TechnologyContext);
        var exclusion = Assert.Single(
            (
                await fresh
                    .GetRequiredService<IInterviewContentExclusions>()
                    .ListAsync(new(), null, Token)
            ).Items
        );
        Assert.Null(exclusion.Content.Text.TechnologyContext);
        Assert.Equal(data.Item.Draft!.Content.Text.Prompt, exclusion.Content.Text.Prompt);
    }

    [Fact]
    public async Task InterviewContent_TimingAndContext_RoundTripsThroughDraftPublicationAndNativeBatch()
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var content = scope.GetRequiredService<IInterviewContentService>();
        var text = data.Item.Draft!.Content.Text with
        {
            EstimatedMinutes = 7,
            TechnologyContext = ".NET / ASP.NET Core; EF Core examples.",
        };
        var saved = await content.SaveDraftAsync(
            data.Item.Slug,
            new(data.Item.Draft.Content with { Text = text }, "", data.Item.Version),
            Token
        );
        Assert.Equal(text.TechnologyContext, saved.Draft!.Content.Text.TechnologyContext);
        await using var restarted = fixture.Services(data.Owner, data.Organization);
        content = restarted.GetRequiredService<IInterviewContentService>();
        saved = await content.GetAsync(saved.Slug, Token);
        Assert.Equal(7, saved.Draft!.Content.Text.EstimatedMinutes);
        await restarted
            .GetRequiredService<ICriteriaService>()
            .PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        saved = await content.GetAsync(saved.Slug, Token);
        var published = await content.PublishAsync(
            saved.Slug,
            new(saved.Version, saved.SourceVersion),
            Token
        );
        var revised = await content.ReviseAsync(published.Slug, published.Version, Token);
        await content.SaveDraftAsync(
            revised.Slug,
            new(
                revised.Draft!.Content with
                {
                    Text = text with { EstimatedMinutes = 12 },
                },
                "",
                revised.Version
            ),
            Token
        );
        Assert.Equal(
            7,
            (await content.GetRevisionAsync(saved.Slug, 1, Token)).Content.Text.EstimatedMinutes
        );
        var batches = restarted.GetRequiredService<IInterviewContentBatches>();
        var batch = await batches.GenerateAsync(
            new(
                data.Criterion.Slug,
                1,
                InterviewContentKind.Question,
                2,
                "",
                "Draft .NET discussion questions."
            )
            {
                TechnologyContext = text.TechnologyContext,
            },
            Token
        );
        Assert.Equal(text.TechnologyContext, batch.TechnologyContext);
        Assert.All(
            batch.Proposal!.Items,
            item =>
            {
                Assert.True(item.Text.EstimatedMinutes > 0);
                Assert.Equal(text.TechnologyContext, item.Text.TechnologyContext);
            }
        );
        batch = await batches.ApplyAsync(batch.Id, new(batch.Version, [0]), Token);
        var created = await content.GetAsync(Assert.Single(batch.CreatedDrafts).Slug, Token);
        Assert.Equal(text.TechnologyContext, created.Draft!.Content.Text.TechnologyContext);
        Assert.NotNull(created.Draft.Content.Text.EstimatedMinutes);
    }
}
