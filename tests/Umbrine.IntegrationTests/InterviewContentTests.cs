using System.Text.Json;
using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewContentTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    internal sealed record Workspace(
        Guid Owner,
        Guid Organization,
        CriterionDetail Criterion,
        InterviewContentDetail Item
    );

    internal async Task<Workspace> PrepareAsync()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(owner, new(InterviewContentPermissions.Maintain, true, 0), Token);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.CreateAsync(Token);
        criterion = await criteria.SaveDraftAsync(
            criterion.Slug,
            new(
                new(
                    "HTTP APIs",
                    "Design APIs",
                    criterion
                        .Draft!.Content.Levels.Select(level =>
                            level with
                            {
                                Description = "Observable " + level.Label + " behavior.",
                            }
                        )
                        .ToArray()
                ),
                "",
                criterion.Version
            ),
            Token
        );
        var service = scope.GetRequiredService<IInterviewContentService>();
        var item = await service.CreateAsync(InterviewContentKind.PracticalExercise, Token);
        item = await service.SaveDraftAsync(
            item.Slug,
            new(
                item.Draft!.Content with
                {
                    Text = new(
                        "Idempotent requests",
                        "Implement an endpoint and test retries.",
                        "HTTP",
                        "Explains retries",
                        "Ignores duplicates",
                        "Test failures"
                    ),
                    Criteria =
                    [
                        new(
                            criterion.Slug,
                            1,
                            [new("strong", "Concrete evidence.", "Probe depth.")]
                        ),
                    ],
                },
                "Human background notes",
                item.Version
            ),
            Token
        );
        return new(owner, organization, criterion, item);
    }

    [Fact]
    public async Task InterviewContent_PublicationAndRevision_PreservesImmutablePublishedReferences()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewContentService>();
        var item = data.Item;
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.PublishAsync(item.Slug, new(item.Version, item.SourceVersion), Token)
        );
        await scope
            .GetRequiredService<ICriteriaService>()
            .PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.PublishAsync(item.Slug, new(item.Version, item.SourceVersion), Token)
        );
        item = await service.GetAsync(item.Slug, Token);
        var published = await service.PublishAsync(
            item.Slug,
            new(item.Version, item.SourceVersion),
            Token
        );
        Assert.Null(published.Draft);
        Assert.NotNull(published.Published!.PublishedAt);
        Assert.Equal(
            JsonSerializer.Serialize(data.Item.Draft!.Content.Text),
            JsonSerializer.Serialize(published.Published.Content.Text)
        );
        Assert.Equal(data.Item.Draft.Content.Kind, published.Published.Content.Kind);
        Assert.Equal(
            JsonSerializer.Serialize(data.Item.Draft.Content.Criteria),
            JsonSerializer.Serialize(published.Published.Content.Criteria)
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveDraftAsync(item.Slug, new(data.Item.Draft.Content, "", item.Version), Token)
        );
        var revised = await service.ReviseAsync(item.Slug, published.Version, Token);
        Assert.Equal(2, revised.Draft!.Number);
        await service.SaveDraftAsync(
            item.Slug,
            new(
                revised.Draft.Content with
                {
                    Text = revised.Draft.Content.Text with { Prompt = "A new exercise" },
                },
                "Revised notes",
                revised.Version
            ),
            Token
        );
        var original = await service.GetRevisionAsync(item.Slug, 1, Token);
        Assert.Equal("Implement an endpoint and test retries.", original.Content.Text.Prompt);
        Assert.Equal("Human background notes", original.Context);
        Assert.Equal(1, Assert.Single(original.Content.Criteria).Revision);
        var list = await service.ListAsync(
            new(),
            "Idempotent",
            "draft",
            InterviewContentKind.PracticalExercise,
            "published",
            false,
            Token
        );
        Assert.Single(list.Items);
        Assert.Empty(
            (
                await service.ListAsync(
                    new(),
                    null,
                    null,
                    InterviewContentKind.Question,
                    "name",
                    false,
                    Token
                )
            ).Items
        );
        Assert.Contains((await service.GetHistoryAsync(item.Slug, new(), Token)).Items, entry =>
            entry.Action == "interview-content.published"
        );
    }

    [Fact]
    public async Task InterviewContent_InvalidReferencesAndLevelGuidance_RefusesForeignSourcesAndPublication()
    {
        var data = await PrepareAsync();
        var other = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewContentService>();
        await Assert.ThrowsAsync<CriterionNotFoundException>(() =>
            service.SaveDraftAsync(
                data.Item.Slug,
                new(
                    data.Item.Draft!.Content with
                    {
                        Criteria = [new(other.Criterion.Slug, 1, [])],
                    },
                    "",
                    data.Item.Version
                ),
                Token
            )
        );
        var invalid = await service.SaveDraftAsync(
            data.Item.Slug,
            new(
                data.Item.Draft!.Content with
                {
                    Criteria = [new(data.Criterion.Slug, 1, [new("retired", "", "")])],
                },
                "",
                data.Item.Version
            ),
            Token
        );
        await scope
            .GetRequiredService<ICriteriaService>()
            .PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        invalid = await service.GetAsync(invalid.Slug, Token);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            service.PublishAsync(invalid.Slug, new(invalid.Version, invalid.SourceVersion), Token)
        );
        await using var foreign = fixture.Services(other.Owner, other.Organization);
        await Assert.ThrowsAsync<InterviewContentNotFoundException>(() =>
            foreign.GetRequiredService<IInterviewContentService>().GetAsync(data.Item.Slug, Token)
        );
    }

    [Fact]
    public async Task InterviewContentConversation_RestartRefineAndApply_PreservesManualFieldsSourcesAndVisibleHistory()
    {
        var data = await PrepareAsync();
        InterviewContentConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            conversation = await scope
                .GetRequiredService<IInterviewContentConversations>()
                .GenerateProposalAsync(
                    data.Item.Slug,
                    new(data.Item.Version, "Draft an exercise"),
                    Token
                );
            Assert.Equal("review", conversation.Status);
            Assert.Equal(
                data.Item.Version,
                (
                    await scope
                        .GetRequiredService<IInterviewContentService>()
                        .GetAsync(data.Item.Slug, Token)
                ).Version
            );
        }
        // Reconstruct the production graph and EF working-history provider from the committed native checkpoint.
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var service = fresh.GetRequiredService<IInterviewContentService>();
        var saved = await service.SaveDraftAsync(
            data.Item.Slug,
            new(
                data.Item.Draft!.Content with
                {
                    Text = data.Item.Draft.Content.Text with { Name = "My exact title" },
                },
                "New human notes",
                data.Item.Version
            ),
            Token
        );
        var conversations = fresh.GetRequiredService<IInterviewContentConversations>();
        Assert.True((await conversations.GetLatestConversationAsync(saved.Slug, Token))!.IsStale);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                saved.Slug,
                conversation.Id,
                new(saved.Version, conversation.Version),
                Token
            )
        );
        conversation = await conversations.RefineProposalAsync(
            saved.Slug,
            conversation.Id,
            new(
                saved.Version,
                conversation.Version,
                "Improve failure follow-ups; preserve my title"
            ),
            Token
        );
        Assert.Equal("My exact title", conversation.Proposal!.Text.Name);
        Assert.Contains(
            "failure",
            conversation.Proposal.Text.FollowUps,
            StringComparison.OrdinalIgnoreCase
        );
        var applied = await conversations.ApplyProposalAsync(
            saved.Slug,
            conversation.Id,
            new(saved.Version, conversation.Version),
            Token
        );
        Assert.Equal("My exact title", applied.Draft!.Content.Text.Name);
        Assert.Equal("New human notes", applied.Draft.Context);
        Assert.Equal(saved.Draft!.Content.Kind, applied.Draft.Content.Kind);
        Assert.Equal(
            saved.Draft.Content.Criteria.Select(reference =>
                (reference.CriterionSlug, reference.Revision)
            ),
            applied.Draft.Content.Criteria.Select(reference =>
                (reference.CriterionSlug, reference.Revision)
            )
        );
        Assert.Equal(
            data.Criterion.Draft!.Content.Levels.Count,
            Assert.Single(applied.Draft.Content.Criteria).LevelGuidance.Count
        );
        Assert.Equal(
            conversation.Proposal.Criteria.SelectMany(reference => reference.LevelGuidance),
            applied.Draft.Content.Criteria.SelectMany(reference => reference.LevelGuidance)
        );
        var completed = await conversations.GetLatestConversationAsync(saved.Slug, Token);
        Assert.Equal("applied", completed!.Status);
        Assert.Equal(2, completed.Messages.Count(message => message.Role == "user"));
        Assert.Equal(2, completed.Messages.Count(message => message.Proposal is not null));
        var db = fresh.GetRequiredService<HiringDbContext>();
        Assert.True(await db.Set<AgentCheckpoint>().AnyAsync(Token));
        Assert.True(await db.Set<AgentHistorySnapshot>().AnyAsync(Token));
    }

    [Fact]
    public async Task InterviewContentRefinement_UnlinkedRubric_StartsFreshWorkingHistory()
    {
        var data = await PrepareAsync();
        const string unlinked = "Observable ";
        const string firstInstruction = "Draft from both linked rubrics.";
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var criteria = scope.GetRequiredService<ICriteriaService>();
            var current = await criteria.CreateAsync(Token);
            current = await criteria.SaveDraftAsync(
                current.Slug,
                new(
                    new(
                        "Retry design",
                        "Design retries",
                        current
                            .Draft!.Content.Levels.Select(level =>
                                level with
                                {
                                    Description = "Current " + level.Label + " evidence.",
                                }
                            )
                            .ToArray()
                    ),
                    "",
                    current.Version
                ),
                Token
            );
            var service = scope.GetRequiredService<IInterviewContentService>();
            var guidance = new InterviewLevelGuidance[]
            {
                new("strong", "Concrete evidence.", "Probe depth."),
            };
            var linked = await service.SaveDraftAsync(
                data.Item.Slug,
                new(
                    data.Item.Draft!.Content with
                    {
                        Criteria =
                        [
                            data.Item.Draft.Content.Criteria[0],
                            new(current.Slug, 1, guidance),
                        ],
                    },
                    data.Item.Draft.Context,
                    data.Item.Version
                ),
                Token
            );
            var conversation = await scope
                .GetRequiredService<IInterviewContentConversations>()
                .GenerateProposalAsync(
                    data.Item.Slug,
                    new(linked.Version, firstInstruction),
                    Token
                );
            Assert.Contains(fixture.InferenceClients.Requests.Last(), message =>
                message.Text.Contains(unlinked, StringComparison.Ordinal)
            );
            Assert.NotNull(conversation.Proposal);

            // Unlinking the first rubric removes it from the item's sources.
            await service.SaveDraftAsync(
                data.Item.Slug,
                new(
                    linked.Draft!.Content with
                    {
                        Criteria = [new(current.Slug, 1, guidance)],
                    },
                    linked.Draft.Context,
                    linked.Version
                ),
                Token
            );
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var conversations = fresh.GetRequiredService<IInterviewContentConversations>();
        var retained = (await conversations.GetLatestConversationAsync(data.Item.Slug, Token))!;
        var item = await fresh
            .GetRequiredService<IInterviewContentService>()
            .GetAsync(data.Item.Slug, Token);
        const string restartInstruction = "Draft only from the linked rubric.";
        var before = fixture.InferenceClients.Calls;
        var refined = await conversations.RefineProposalAsync(
            data.Item.Slug,
            retained.Id,
            new(item.Version, retained.Version, restartInstruction),
            Token
        );

        var restarted = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.StartsFreshTurn(restarted, unlinked, firstInstruction);
        Assert.Contains(refined.Messages, message => message.Text == firstInstruction);
        Assert.DoesNotContain(refined.Proposal!.Criteria, reference =>
            reference.CriterionSlug == data.Criterion.Slug
        );

        // Unchanged sources keep the conversation's working history.
        before = fixture.InferenceClients.Calls;
        await conversations.RefineProposalAsync(
            data.Item.Slug,
            refined.Id,
            new(item.Version, refined.Version, "Improve failure follow-ups."),
            Token
        );

        var resumed = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.DoesNotContain(resumed[0], message =>
            message.Text.Contains(unlinked, StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task InterviewContentConversation_ChangedRubricOrRevokedAuthority_RefusesApply()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversations = scope.GetRequiredService<IInterviewContentConversations>();
        var original = await conversations.GenerateProposalAsync(
            data.Item.Slug,
            new(data.Item.Version, "Draft question"),
            Token
        );
        var criteria = scope.GetRequiredService<ICriteriaService>();
        await criteria.SaveDraftAsync(
            data.Criterion.Slug,
            new(
                data.Criterion.Draft!.Content with
                {
                    Description = "New requirements",
                },
                "",
                data.Criterion.Version
            ),
            Token
        );
        Assert.True(
            (await conversations.GetLatestConversationAsync(data.Item.Slug, Token))!.IsStale
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                data.Item.Slug,
                original.Id,
                new(data.Item.Version, original.Version),
                Token
            )
        );
        var refined = await conversations.RefineProposalAsync(
            data.Item.Slug,
            original.Id,
            new(data.Item.Version, original.Version, "Use current rubric"),
            Token
        );
        Assert.False(refined.IsStale);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(InterviewContentPermissions.Maintain, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            conversations.ApplyProposalAsync(
                data.Item.Slug,
                refined.Id,
                new(data.Item.Version, refined.Version),
                Token
            )
        );
    }

    [Fact]
    public async Task InterviewContentConversation_AnotherMaintainer_CannotReadOrApplyPrivateProposal()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversation = await scope
            .GetRequiredService<IInterviewContentConversations>()
            .GenerateProposalAsync(
                data.Item.Slug,
                new(data.Item.Version, "Private author instruction"),
                Token
            );
        var member = (await fixture.Account("content-coauthor-" + Guid.NewGuid())).Id;
        await using (var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                "INSERT INTO access.memberships (\"OrganizationId\", \"UserId\", \"IsActive\", \"CanAdminister\", \"CanManageBusinessGrants\", \"Version\", \"AdmittedAt\") VALUES (@org, @user, true, false, false, 1, now())",
                connection
            );
            command.Parameters.AddWithValue("org", data.Organization);
            command.Parameters.AddWithValue("user", member);
            await command.ExecuteNonQueryAsync(Token);
        }

        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(
            member,
            new(InterviewContentPermissions.Maintain, true, 0),
            Token
        );
        await permissions.ChangeAsync(member, new(HiringPermissions.View, true, 0), Token);
        await using var other = fixture.Services(member, data.Organization);
        var conversations = other.GetRequiredService<IInterviewContentConversations>();
        Assert.Null(await conversations.GetLatestConversationAsync(data.Item.Slug, Token));
        await Assert.ThrowsAsync<InterviewContentNotFoundException>(() =>
            conversations.ApplyProposalAsync(
                data.Item.Slug,
                conversation.Id,
                new(data.Item.Version, conversation.Version),
                Token
            )
        );
        Assert.NotNull(
            await other
                .GetRequiredService<IInterviewContentService>()
                .GetAsync(data.Item.Slug, Token)
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewContentConversation_ProviderFailure_PreservesSelectedNativeHead(
        bool refining
    )
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversations = scope.GetRequiredService<IInterviewContentConversations>();
        var original = refining
            ? await conversations.GenerateProposalAsync(
                data.Item.Slug,
                new(data.Item.Version, "Initial draft"),
                Token
            )
            : null;
        var db = scope.GetRequiredService<HiringDbContext>();
        var history = await db.Set<AgentHistorySnapshot>().CountAsync(Token);
        var checkpoints = await db.Set<AgentCheckpoint>().CountAsync(Token);
        fixture.InferenceClients.BeforeResponse = _ =>
            throw new InvalidOperationException("Private provider details");
        try
        {
            await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                original is null
                    ? conversations.GenerateProposalAsync(
                        data.Item.Slug,
                        new(data.Item.Version, "Failed draft"),
                        Token
                    )
                    : conversations.RefineProposalAsync(
                        data.Item.Slug,
                        original.Id,
                        new(data.Item.Version, original.Version, "Failed draft"),
                        Token
                    )
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var retained = await fresh
            .GetRequiredService<IInterviewContentConversations>()
            .GetLatestConversationAsync(data.Item.Slug, Token);
        Assert.NotNull(retained);
        Assert.Equal(refining ? "review" : "failed", retained.Status);
        Assert.Contains(retained.Messages, message => message.Text == "failed");
        Assert.DoesNotContain(retained.Messages, message =>
            message.Text.Contains("Private provider", StringComparison.Ordinal)
        );
        var restored = fresh.GetRequiredService<HiringDbContext>();
        Assert.Equal(history, await restored.Set<AgentHistorySnapshot>().CountAsync(Token));
        Assert.Equal(checkpoints, await restored.Set<AgentCheckpoint>().CountAsync(Token));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewContentPersistence_TenantAndPublishedGuards_RefuseWrites(
        bool asynchronous
    )
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        var type = db
            .Model.GetEntityTypes()
            .Single(entity => entity.ClrType.Name == "InterviewContentItem")
            .ClrType;
        var entry = db.Add(Activator.CreateInstance(type, nonPublic: true)!);
        entry.Property("OrganizationId").CurrentValue = Guid.NewGuid();
        entry.Property("Id").CurrentValue = Guid.NewGuid();
        entry.Property("Slug").CurrentValue = "foreign";
        if (asynchronous)
            await Assert.ThrowsAsync<TenantOwnershipException>(() => db.SaveChangesAsync(Token));
        else
            Assert.Throws<TenantOwnershipException>(() => db.SaveChanges());
        db.ChangeTracker.Clear();
        await scope
            .GetRequiredService<ICriteriaService>()
            .PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        var service = scope.GetRequiredService<IInterviewContentService>();
        var item = await service.GetAsync(data.Item.Slug, Token);
        await service.PublishAsync(item.Slug, new(item.Version, item.SourceVersion), Token);
        var revision = db
            .ChangeTracker.Entries()
            .Single(row => row.Metadata.ClrType.Name == "InterviewContentRevisionRow");
        revision.ComplexProperty("Text").Property("Name").CurrentValue = "Tampered";
        if (asynchronous)
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(Token));
        else
            Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }
}
