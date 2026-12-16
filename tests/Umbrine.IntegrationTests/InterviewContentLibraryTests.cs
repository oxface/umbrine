using System.Text.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewContentLibraryTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<InterviewContentTests.Workspace> PrepareAsync() =>
        new InterviewContentTests(fixture).PrepareAsync();

    [Fact]
    public async Task InterviewContentBatch_ProposalWithoutOptionalMetadata_RemainsReadable()
    {
        var data = await PrepareAsync();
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
        // Exercise persisted JSON without the newly added metadata, rather than a CLR default.
        await using (var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString))
        {
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                """
                UPDATE hiring.interview_content_batches
                SET "ProposalJson" = jsonb_set("ProposalJson", '{Items}',
                    (SELECT jsonb_agg(jsonb_set(item, '{Text}', (item->'Text') - 'TechnologyKeys' - 'EstimatedMinutes' - 'TechnologyContext'))
                     FROM jsonb_array_elements("ProposalJson"->'Items') item))
                WHERE "Id" = @id
                """,
                connection
            );
            command.Parameters.AddWithValue("id", batch.Id);
            Assert.Equal(1, await command.ExecuteNonQueryAsync(Token));
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var restored = await fresh
            .GetRequiredService<IInterviewContentBatches>()
            .GetAsync(batch.Id, Token);
        Assert.Equal(2, restored.Proposal!.Items.Count);
        Assert.All(restored.Proposal.Items, item =>
        {
            Assert.Null(item.Text.EstimatedMinutes);
            Assert.Null(item.Text.TechnologyContext);
        });
    }

    [Fact]
    public async Task InterviewContentCriteria_CountsWorkingItems_MatchesVisibleLibrary()
    {
        var data = await PrepareAsync();
        await PrepareAsync(); // Another organization's identical criterion name must not affect counts.
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewContentService>();
        var question = await service.CreateAsync(
            InterviewContentKind.Question,
            Token,
            new(data.Criterion.Slug, 1, [])
        );
        question = await service.SaveDraftAsync(
            question.Slug,
            new(
                question.Draft!.Content with
                {
                    Text = data.Item.Draft!.Content.Text,
                },
                "",
                question.Version
            ),
            Token
        );
        var page = await service.ListCriteriaAsync(new(), "HTTP", null, "name", false, Token);
        var counts = Assert.Single(page.Items);
        Assert.Equal(data.Criterion.Slug, counts.Slug);
        Assert.Equal(1, counts.QuestionCount);
        Assert.Equal(1, counts.ExerciseCount);

        var criteria = scope.GetRequiredService<ICriteriaService>();
        await criteria.PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        var current = await service.GetAsync(question.Slug, Token);
        var published = await service.PublishAsync(
            current.Slug,
            new(current.Version, current.SourceVersion),
            Token
        );
        await service.ReviseAsync(published.Slug, published.Version, Token);
        counts = Assert.Single(
            (await service.ListCriteriaAsync(new(), null, null, null, false, Token)).Items
        );
        Assert.Equal(1, counts.QuestionCount); // A publication plus a working draft is one item.

        await scope
            .GetRequiredService<IInterviewContentExclusions>()
            .ExcludeAsync(data.Item.Slug, new(data.Item.Version, "Prefer another scenario"), Token);
        current = await service.GetAsync(question.Slug, Token);
        await service.RemoveAsync(current.Slug, current.Version, Token);
        counts = Assert.Single(
            (await service.ListCriteriaAsync(new(), null, null, null, false, Token)).Items
        );
        Assert.Equal(0, counts.QuestionCount);
        Assert.Equal(0, counts.ExerciseCount);
        Assert.Empty(
            (await service.ListCriteriaAsync(new(1, 1), null, null, null, false, Token)).Items
        );
        Assert.Empty(
            (await service.ListCriteriaAsync(new(), "missing", null, null, false, Token)).Items
        );
    }

    [Fact]
    public async Task InterviewContentLibrary_CriterionFilter_ReturnsOnlyLinkedItems()
    {
        var data = await PrepareAsync();
        var other = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewContentService>();
        var own = await service.ListAsync(
            new(),
            null,
            null,
            null,
            null,
            false,
            Token,
            data.Criterion.Slug
        );
        Assert.Equal(data.Item.Slug, Assert.Single(own.Items).Slug);
        Assert.Empty(
            (
                await service.ListAsync(
                    new(),
                    null,
                    null,
                    null,
                    null,
                    false,
                    Token,
                    other.Criterion.Slug
                )
            ).Items
        );
    }

    [Fact]
    public async Task InterviewContentRemoval_UnusedDraft_DeletesWhileKeepingAudit()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IInterviewContentService>();
        var removed = await service.RemoveAsync(data.Item.Slug, data.Item.Version, Token);
        Assert.Equal(InterviewContentRemovalKind.Deleted, removed.Kind);
        await Assert.ThrowsAsync<InterviewContentNotFoundException>(() =>
            service.GetAsync(data.Item.Slug, Token)
        );
        var db = scope.GetRequiredService<HiringDbContext>();
        Assert.Contains(await db.Set<AuditRecord>().ToArrayAsync(Token), row =>
            row.Action == "interview-content.deleted"
            && row.SubjectKey == data.Item.Id.ToString("D")
        );
    }

    [Fact]
    public async Task InterviewContentRemoval_PublishedItem_ArchivesAndRestoresWithoutEditingHistory()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        await criteria.PublishAsync(data.Criterion.Slug, data.Criterion.Version, Token);
        var service = scope.GetRequiredService<IInterviewContentService>();
        var current = await service.GetAsync(data.Item.Slug, Token);
        var published = await service.PublishAsync(
            current.Slug,
            new(current.Version, current.SourceVersion),
            Token
        );
        Assert.Equal(
            InterviewContentRemovalKind.Archived,
            (await service.RemoveAsync(published.Slug, published.Version, Token)).Kind
        );
        var archived = await service.GetAsync(published.Slug, Token);
        Assert.True(archived.IsArchived);
        Assert.Empty((await service.ListAsync(new(), null, null, null, null, false, Token)).Items);
        Assert.Single(
            (await service.ListAsync(new(), null, "archived", null, null, false, Token)).Items
        );
        Assert.Equal(
            JsonSerializer.Serialize(published.Published!.Content.Text),
            JsonSerializer.Serialize(
                (await service.GetRevisionAsync(published.Slug, 1, Token)).Content.Text
            )
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.ReviseAsync(archived.Slug, archived.Version, Token)
        );
        var restored = await service.RestoreAsync(archived.Slug, archived.Version, Token);
        Assert.False(restored.IsArchived);
        Assert.Single((await service.ListAsync(new(), null, null, null, null, false, Token)).Items);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.RemoveAsync(restored.Slug, archived.Version, Token)
        );
    }

    [Fact]
    public async Task InterviewContentBatch_RefineSelectAndApply_CreatesOnlySelectedDraftsAndRemembersOthers()
    {
        var data = await PrepareAsync();
        await using var first = fixture.Services(data.Owner, data.Organization);
        var batches = first.GetRequiredService<IInterviewContentBatches>();
        var batch = await batches.GenerateAsync(
            new(
                data.Criterion.Slug,
                1,
                InterviewContentKind.Question,
                3,
                "Interview preparation",
                "Draft three distinct questions."
            ),
            Token
        );
        Assert.Equal(3, batch.Proposal!.Items.Count);
        Assert.Empty(batch.CreatedDrafts);
        Assert.Equal(
            1,
            (
                await first
                    .GetRequiredService<IInterviewContentService>()
                    .ListAsync(new(), null, null, null, null, false, Token)
            ).TotalCount
        );
        await using var restarted = fixture.Services(data.Owner, data.Organization);
        batches = restarted.GetRequiredService<IInterviewContentBatches>();
        batch = await batches.RefineAsync(
            batch.Id,
            new(batch.Version, "Add failure follow-ups."),
            Token
        );
        Assert.Equal(2, batch.Messages.Count(x => x.Role == "user"));
        var before = batch.Version;
        batch = await batches.ApplyAsync(batch.Id, new(before, [0, 2]), Token);
        Assert.Equal("applied", batch.Status);
        Assert.Equal(2, batch.CreatedDrafts.Count);
        var excluded = await restarted
            .GetRequiredService<IInterviewContentExclusions>()
            .ListAsync(new(), data.Criterion.Slug, Token);
        Assert.Single(excluded.Items);
        var content = restarted.GetRequiredService<IInterviewContentService>();
        foreach (var slug in batch.CreatedDrafts)
        {
            var item = await content.GetAsync(slug.Slug, Token);
            Assert.NotNull(item.Draft);
            Assert.Null(item.Published);
            Assert.Equal(
                data.Criterion.Slug,
                Assert.Single(item.Draft.Content.Criteria).CriterionSlug
            );
        }

        await Assert.ThrowsAsync<HiringConflictException>(() =>
            batches.ApplyAsync(batch.Id, new(before, [0, 2]), Token)
        );
        var next = await batches.GenerateAsync(
            new(
                data.Criterion.Slug,
                1,
                InterviewContentKind.Question,
                2,
                "",
                "Draft different questions."
            ),
            Token
        );
        var input = JsonSerializer.Deserialize<InterviewContentBatchInput>(
            fixture
                .InferenceClients.Requests.Last()
                .Last(x => x.Role == Microsoft.Extensions.AI.ChatRole.User)
                .Text,
            JsonSerializerOptions.Web
        )!;
        Assert.Equal(3, input.Library.Existing.Count);
        Assert.Single(input.Library.Excluded);
        Assert.DoesNotContain(next.Proposal!.Items, item =>
            item.Text.Prompt == excluded.Items[0].Content!.Text.Prompt
        );
    }

    [Fact]
    public async Task InterviewContentBatch_LibraryOutgrowsInferenceLimit_KeepsSavedWorkReadable()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var batches = scope.GetRequiredService<IInterviewContentBatches>();
        var first = await batches.GenerateAsync(
            new(data.Criterion.Slug, 1, InterviewContentKind.Question, 2, "", "Draft questions."),
            Token
        );
        first = await batches.ApplyAsync(first.Id, new(first.Version, [0, 1]), Token);
        var pending = await batches.GenerateAsync(
            new(
                data.Criterion.Slug,
                1,
                InterviewContentKind.Question,
                2,
                "",
                "Draft other questions."
            ),
            Token
        );
        var content = scope.GetRequiredService<IInterviewContentService>();
        for (var index = 0; index < 201; index++)
            await content.CreateAsync(
                InterviewContentKind.Question,
                Token,
                new(data.Criterion.Slug, 1, [])
            );

        Assert.Equal(2, (await batches.GetAsync(first.Id, Token)).CreatedDrafts.Count);
        var restored = await batches.GetAsync(pending.Id, Token);
        Assert.True(restored.IsStale);
        Assert.NotNull(restored.Proposal);
        var error = await Assert.ThrowsAsync<HiringValidationException>(() =>
            batches.RefineAsync(pending.Id, new(pending.Version, "Improve follow-ups."), Token)
        );
        Assert.Equal("hiring.assistance.input-too-long", error.Message);
    }

    [Fact]
    public async Task InterviewContentBatch_SourceChanges_RequiresRefinementBeforeApply()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var batches = scope.GetRequiredService<IInterviewContentBatches>();
        var batch = await batches.GenerateAsync(
            new(data.Criterion.Slug, 1, InterviewContentKind.Question, 2, "", "Draft questions."),
            Token
        );
        await scope
            .GetRequiredService<IInterviewContentExclusions>()
            .ExcludeAsync(data.Item.Slug, new(data.Item.Version, "Prefer other angles."), Token);
        Assert.True((await batches.GetAsync(batch.Id, Token)).IsStale);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            batches.ApplyAsync(batch.Id, new(batch.Version, [0]), Token)
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        batches = fresh.GetRequiredService<IInterviewContentBatches>();
        batch = await batches.RefineAsync(
            batch.Id,
            new(batch.Version, "Use current exclusions."),
            Token
        );
        Assert.False(batch.IsStale);
        batch = await batches.ApplyAsync(batch.Id, new(batch.Version, [0]), Token);
        Assert.Single(batch.CreatedDrafts);
    }

    [Fact]
    public async Task InterviewContentBatchRefinement_RemovedLibraryItem_StartsFreshWorkingHistory()
    {
        var data = await PrepareAsync();
        var removed = data.Item.Draft!.Content.Text.Prompt;
        const string firstInstruction = "Draft questions unlike the library.";
        InterviewContentBatch batch;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            batch = await scope
                .GetRequiredService<IInterviewContentBatches>()
                .GenerateAsync(
                    new(
                        data.Criterion.Slug,
                        1,
                        InterviewContentKind.Question,
                        2,
                        "",
                        firstInstruction
                    ),
                    Token
                );
            Assert.Contains(fixture.InferenceClients.Requests.Last(), message =>
                message.Text.Contains(removed, StringComparison.Ordinal)
            );

            // Deleting the unused draft removes it from the batch's library context.
            await scope
                .GetRequiredService<IInterviewContentService>()
                .RemoveAsync(data.Item.Slug, data.Item.Version, Token);
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var batches = fresh.GetRequiredService<IInterviewContentBatches>();
        Assert.True((await batches.GetAsync(batch.Id, Token)).IsStale);
        const string restartInstruction = "Draft questions from the current library.";
        var before = fixture.InferenceClients.Calls;
        batch = await batches.RefineAsync(batch.Id, new(batch.Version, restartInstruction), Token);

        var restarted = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.StartsFreshTurn(restarted, removed, firstInstruction);
        Assert.Null(ReadInput(restarted[^1]).CurrentDraft);
        Assert.False(batch.IsStale);
        Assert.Contains(batch.Messages, message => message.Text == firstInstruction);

        // Unchanged sources keep the batch's working history and latest proposal.
        before = fixture.InferenceClients.Calls;
        await batches.RefineAsync(batch.Id, new(batch.Version, "Add failure follow-ups."), Token);

        var resumed = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.DoesNotContain(resumed[0], message =>
            message.Text.Contains(removed, StringComparison.Ordinal)
        );
        Assert.NotNull(ReadInput(resumed[^1]).CurrentDraft);

        static InterviewContentBatchInput ReadInput(
            Microsoft.Extensions.AI.ChatMessage[] request
        ) =>
            JsonSerializer.Deserialize<InterviewContentBatchInput>(
                request.Last(message => message.Role == Microsoft.Extensions.AI.ChatRole.User).Text,
                JsonSerializerOptions.Web
            )!;
    }

    [Fact]
    public async Task InterviewContentExclusions_OtherOwnerOrOrganization_CannotReadRestoreOrInfluenceGeneration()
    {
        var data = await PrepareAsync();
        var other = await PrepareAsync();
        await using var own = fixture.Services(data.Owner, data.Organization);
        var exclusions = own.GetRequiredService<IInterviewContentExclusions>();
        await exclusions.ExcludeAsync(
            data.Item.Slug,
            new(data.Item.Version, "Private reason"),
            Token
        );
        var entry = Assert.Single((await exclusions.ListAsync(new(), null, Token)).Items);
        await using var foreign = fixture.Services(other.Owner, other.Organization);
        var otherExclusions = foreign.GetRequiredService<IInterviewContentExclusions>();
        Assert.Empty((await otherExclusions.ListAsync(new(), null, Token)).Items);
        await Assert.ThrowsAsync<InterviewContentNotFoundException>(() =>
            otherExclusions.RestoreAsync(entry.Id, Token)
        );
        await exclusions.RestoreAsync(entry.Id, Token);
        Assert.Empty((await exclusions.ListAsync(new(), null, Token)).Items);
    }

    [Fact]
    public async Task InterviewContentExclusions_ViewerWithoutCriterionView_CannotSnapshotLinkedRevision()
    {
        var data = await PrepareAsync();
        var member = await AddMemberAsync(data, InterviewContentPermissions.View);
        await using var viewer = fixture.Services(member, data.Organization);
        // The ordinary reader resolves the linked rubric revision and denies this member.
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            viewer.GetRequiredService<IInterviewContentService>().GetAsync(data.Item.Slug, Token)
        );
        var exclusions = viewer.GetRequiredService<IInterviewContentExclusions>();
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            exclusions.ExcludeAsync(data.Item.Slug, new(data.Item.Version, "Probe"), Token)
        );
        Assert.Empty((await exclusions.ListAsync(new(), null, Token)).Items);
        Assert.Empty((await exclusions.ListAsync(new(), data.Criterion.Slug, Token)).Items);
    }

    [Fact]
    public async Task InterviewContentExclusions_CriterionViewRevoked_ListsOpaqueEntryWithOwnReason()
    {
        var data = await PrepareAsync();
        var member = await AddMemberAsync(data, InterviewContentPermissions.View);
        await using var owner = fixture.Services(data.Owner, data.Organization);
        var permissions = owner.GetRequiredService<IBusinessPermissions>();
        var criterionView = await permissions.ChangeAsync(
            member,
            new(HiringPermissions.View, true, 0),
            Token
        );
        await using (var viewer = fixture.Services(member, data.Organization))
        {
            var exclusions = viewer.GetRequiredService<IInterviewContentExclusions>();
            await exclusions.ExcludeAsync(
                data.Item.Slug,
                new(data.Item.Version, "Private reason"),
                Token
            );
            var visible = Assert.Single((await exclusions.ListAsync(new(), null, Token)).Items);
            Assert.Equal(data.Item.Draft!.Content.Text, visible.Content!.Text);
            Assert.Equal(
                data.Item.Draft.Content.Criteria.SelectMany(reference => reference.LevelGuidance),
                visible.Content.Criteria.SelectMany(reference => reference.LevelGuidance)
            );
        }

        await permissions.ChangeAsync(
            member,
            new(HiringPermissions.View, false, criterionView.Version),
            Token
        );
        await using (var viewer = fixture.Services(member, data.Organization))
        {
            var exclusions = viewer.GetRequiredService<IInterviewContentExclusions>();
            var hidden = Assert.Single(
                (await exclusions.ListAsync(new(), data.Criterion.Slug, Token)).Items
            );
            Assert.Null(hidden.Content);
            Assert.Equal("Private reason", hidden.Reason);
            await exclusions.RestoreAsync(hidden.Id, Token);
            Assert.Empty((await exclusions.ListAsync(new(), null, Token)).Items);
        }
    }

    private async Task<Guid> AddMemberAsync(InterviewContentTests.Workspace data, string permission)
    {
        var member = (await fixture.Account("content-viewer-" + Guid.NewGuid())).Id;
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

        await using var scope = fixture.Services(data.Owner, data.Organization);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(member, new(permission, true, 0), Token);
        return member;
    }

    [Fact]
    public async Task InterviewContentBatch_AdoptionFailure_RollsBackDraftsExclusionsAndNativeHead()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var batches = scope.GetRequiredService<IInterviewContentBatches>();
        var batch = await batches.GenerateAsync(
            new(
                data.Criterion.Slug,
                1,
                InterviewContentKind.Question,
                3,
                "",
                "Draft three questions."
            ),
            Token
        );
        var db = scope.GetRequiredService<HiringDbContext>();
        var writes = 0;
        db.SavingChanges += (_, _) =>
        {
            if (
                db.ChangeTracker.Entries()
                    .Any(entry =>
                        entry.Metadata.ClrType.Name == "InterviewContentItem"
                        && entry.State == EntityState.Added
                    )
                && ++writes == 2
            )
                throw new InvalidOperationException("Simulated second-draft failure.");
        };
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            batches.ApplyAsync(batch.Id, new(batch.Version, [0, 1]), Token)
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var restored = await fresh
            .GetRequiredService<IInterviewContentBatches>()
            .GetAsync(batch.Id, Token);
        Assert.Equal("review", restored.Status);
        Assert.Equal(batch.Version, restored.Version);
        Assert.Empty(restored.CreatedDrafts);
        Assert.Equal(
            1,
            (
                await fresh
                    .GetRequiredService<IInterviewContentService>()
                    .ListAsync(new(), null, null, null, null, false, Token)
            ).TotalCount
        );
        Assert.Empty(
            (
                await fresh
                    .GetRequiredService<IInterviewContentExclusions>()
                    .ListAsync(new(), null, Token)
            ).Items
        );
        restored = await fresh
            .GetRequiredService<IInterviewContentBatches>()
            .ApplyAsync(batch.Id, new(batch.Version, [0]), Token);
        Assert.Single(restored.CreatedDrafts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewContentBatch_ProviderFailure_PreservesCommittedReview(bool refining)
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var batches = scope.GetRequiredService<IInterviewContentBatches>();
        var batch = refining
            ? await batches.GenerateAsync(
                new(
                    data.Criterion.Slug,
                    1,
                    InterviewContentKind.Question,
                    2,
                    "",
                    "Draft questions."
                ),
                Token
            )
            : null;
        fixture.InferenceClients.BeforeResponse = _ =>
            throw new InvalidOperationException("Private provider failure.");
        try
        {
            await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                batch is null
                    ? batches.GenerateAsync(
                        new(
                            data.Criterion.Slug,
                            1,
                            InterviewContentKind.Question,
                            2,
                            "",
                            "Failed generation."
                        ),
                        Token
                    )
                    : batches.RefineAsync(batch.Id, new(batch.Version, "Failed refinement."), Token)
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var retained = await fresh
            .GetRequiredService<IInterviewContentBatches>()
            .GetLatestAsync(data.Criterion.Slug, Token);
        Assert.NotNull(retained);
        Assert.Equal(refining ? "review" : "failed", retained.Status);
        Assert.Contains(retained.Messages, message =>
            message.Role == "activity" && message.Text == "failed"
        );
        if (batch is not null)
            Assert.Equal(
                JsonSerializer.Serialize(batch.Proposal),
                JsonSerializer.Serialize(retained.Proposal)
            );
    }

    [Fact]
    public async Task InterviewContentBatch_Coauthor_CannotInspectOrResumePrivateBatchOrExclusions()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var batches = scope.GetRequiredService<IInterviewContentBatches>();
        var batch = await batches.GenerateAsync(
            new(
                data.Criterion.Slug,
                1,
                InterviewContentKind.Question,
                2,
                "",
                "Private author notes."
            ),
            Token
        );
        await scope
            .GetRequiredService<IInterviewContentExclusions>()
            .ExcludeAsync(
                data.Item.Slug,
                new(data.Item.Version, "Private exclusion reason."),
                Token
            );
        var exclusion = Assert.Single(
            (
                await scope
                    .GetRequiredService<IInterviewContentExclusions>()
                    .ListAsync(new(), null, Token)
            ).Items
        );
        var member = (await fixture.Account("library-coauthor-" + Guid.NewGuid())).Id;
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

        var permissions = scope.GetRequiredService<Umbrine.Access.Contracts.IBusinessPermissions>();
        await permissions.ChangeAsync(
            member,
            new(InterviewContentPermissions.Maintain, true, 0),
            Token
        );
        await permissions.ChangeAsync(member, new(HiringPermissions.View, true, 0), Token);
        await using var other = fixture.Services(member, data.Organization);
        var otherBatches = other.GetRequiredService<IInterviewContentBatches>();
        Assert.Null(await otherBatches.GetLatestAsync(data.Criterion.Slug, Token));
        await Assert.ThrowsAsync<InterviewContentNotFoundException>(() =>
            otherBatches.GetAsync(batch.Id, Token)
        );
        await Assert.ThrowsAsync<InterviewContentNotFoundException>(() =>
            otherBatches.ApplyAsync(batch.Id, new(batch.Version, [0]), Token)
        );
        Assert.Empty(
            (
                await other
                    .GetRequiredService<IInterviewContentExclusions>()
                    .ListAsync(new(), null, Token)
            ).Items
        );
        await Assert.ThrowsAsync<InterviewContentNotFoundException>(() =>
            other
                .GetRequiredService<IInterviewContentExclusions>()
                .RestoreAsync(exclusion.Id, Token)
        );
    }
}
