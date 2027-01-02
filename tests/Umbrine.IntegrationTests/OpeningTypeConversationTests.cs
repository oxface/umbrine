using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OpeningTypeConversationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<(Guid Owner, Guid Organization)> Organization()
    {
        var result = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(result.Owner, result.Organization);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(result.Owner, new(OpeningTypePermissions.Maintain, true, 0), Token);
        return result;
    }

    [Fact]
    public async Task OpeningTypeConversation_UnsupportedDefinition_RefusesBeforeReadingItsPayloadOrCallingProvider()
    {
        var (owner, organization) = await Organization();
        OpeningTypeDetail type;
        OpeningTypeConversation conversation;
        await using (var scope = fixture.Services(owner, organization))
        {
            type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
            conversation = await scope
                .GetRequiredService<IOpeningTypeConversations>()
                .GenerateProposalAsync(type.Slug, new(type.Version, "Create a checklist"), Token);
            await scope
                .GetRequiredService<HiringDbContext>()
                .Database.ExecuteSqlAsync(
                    $"UPDATE hiring.opening_type_conversations SET \"WorkflowVersion\" = 'unsupported', \"CatalogueJson\" = '{{}}'::jsonb WHERE \"OrganizationId\" = {organization} AND \"Id\" = {conversation.Id}",
                    Token
                );
        }

        var calls = fixture.InferenceClients.Calls;
        await using var reader = fixture.Services(owner, organization);
        var service = reader.GetRequiredService<IOpeningTypeConversations>();
        Assert.Null(await service.GetLatestConversationAsync(type.Slug, Token));
        await Assert.ThrowsAsync<OpeningTypeNotFoundException>(() =>
            service.ApplyProposalAsync(
                type.Slug,
                conversation.Id,
                new(type.Version, conversation.Version),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpeningTypeConversation_ExtendIntent_UpdatesDraftOrCreatesPublishedRevision(
        bool published
    )
    {
        var (owner, organization) = await Organization();
        await using var scope = fixture.Services(owner, organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var existing = await criteria.CreateAsync(Token);
        var content = new CriterionDraft(
            "Architecture",
            "Existing requirements.",
            CriterionRatingScales
                .Proficiency.Select(level => new RubricLevelDraft(
                    level.Key,
                    level.Label,
                    "Existing requirement for " + level.Label
                ))
                .ToArray()
        );
        existing = await criteria.SaveDraftAsync(
            existing.Slug,
            new(content, "Source notes", existing.Version),
            Token
        );
        if (published)
            existing = await criteria.PublishAsync(existing.Slug, existing.Version, Token);
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var otherType = await types.CreateAsync(Token);
        otherType = await types.SaveDraftAsync(
            otherType.Slug,
            new(new("Shared type", "Shared scope", "", [new(existing.Slug, 1)]), otherType.Version),
            Token
        );
        var type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<IOpeningTypeConversations>();
        var proposal = await conversations.GenerateProposalAsync(
            type.Slug,
            new(type.Version, "Extend existing source; reuse only"),
            Token
        );
        var suggestion = Assert.Single(proposal.Proposal!.Criteria);
        Assert.Equal(CriterionChangeIntent.Extend, suggestion.ChangeIntent);
        Assert.Equal(CriterionSuggestionAction.Revise, suggestion.Action);
        var preview = Assert.Single(proposal.Changes);
        Assert.Equal(content.Description, preview.Before.Description);
        Assert.Equal(published ? 0 : 1, preview.OtherOpeningTypeCount);
        Assert.NotNull(suggestion.Content);
        Assert.Equal(existing.Version, (await criteria.GetAsync(existing.Slug, Token)).Version);

        type = await conversations.ApplyProposalAsync(
            type.Slug,
            proposal.Id,
            new(type.Version, proposal.Version),
            Token
        );
        var after = await criteria.GetAsync(existing.Slug, Token);
        Assert.Equal(published ? 2 : 1, Assert.Single(type.Draft!.Criteria).Revision);
        Assert.Equal(content.Levels, after.Draft!.Content.Levels);
        Assert.Equal("Source notes", after.Draft.Context);
        if (published)
        {
            Assert.Equal(content.Description, after.Published!.Content.Description);
            Assert.Contains(
                content.Description,
                after.Draft.Content.Description,
                StringComparison.Ordinal
            );
            Assert.NotEqual(content.Description, after.Draft.Content.Description);
        }

        Assert.True(after.Version > existing.Version);
        Assert.Contains(
            content.Description,
            after.Draft.Content.Description,
            StringComparison.Ordinal
        );
        Assert.NotEqual(content.Description, after.Draft.Content.Description);
        var history = await criteria.GetHistoryAsync(existing.Slug, new(0, 25), Token);
        Assert.Contains(history.Items, x => x.Action == "criterion.proposal-applied");

        var applied = (await conversations.GetLatestConversationAsync(type.Slug, Token))!;
        Assert.Null(Assert.Single(applied.Proposal!.Criteria).ChangeIntent);
        Assert.Empty(applied.Changes);
        Assert.Equal(
            1,
            Assert.Single((await types.GetAsync(otherType.Slug, Token)).Draft!.Criteria).Revision
        );
    }

    [Fact]
    public async Task OpeningTypeConversation_ApplyThenRefine_PreservesCreatedIdentityAcrossRestoration()
    {
        using var modelCalls = new ModelCallTransactions(fixture);
        var (owner, org) = await Organization();
        OpeningTypeDetail type;
        OpeningTypeConversation proposal;
        await using (var scope = fixture.Services(owner, org))
        {
            var types = scope.GetRequiredService<IOpeningTypesService>();
            type = await types.CreateAsync(Token);
            type = await types.SaveDraftAsync(
                type.Slug,
                new(new("Engineering", "", "Keep these background notes", []), type.Version),
                Token
            );
            proposal = await scope
                .GetRequiredService<IOpeningTypeConversations>()
                .GenerateProposalAsync(
                    type.Slug,
                    new(type.Version, "Draft practical engineering"),
                    Token
                );
            Assert.Equal(
                0,
                (
                    await scope
                        .GetRequiredService<ICriteriaService>()
                        .ListAsync(new(), null, null, null, false, Token)
                ).TotalCount
            );
            modelCalls.AssertOnlyTheAssistantsOwnOpen();
            Assert.Equal(
                CriterionSuggestionAction.Create,
                Assert.Single(proposal.Proposal!.Criteria).Action
            );
        }

        string created;
        var calls = fixture.InferenceClients.Calls;
        await using (var scope = fixture.Services(owner, org))
        {
            var conversations = scope.GetRequiredService<IOpeningTypeConversations>();
            type = await conversations.ApplyProposalAsync(
                type.Slug,
                proposal.Id,
                new(type.Version, proposal.Version),
                Token
            );
            Assert.Equal(calls, fixture.InferenceClients.Calls);
            created = Assert.Single(type.Draft!.Criteria).CriterionSlug;
            Assert.Equal("Keep these background notes", type.Draft.Content.BackgroundNotes);
            proposal = (await conversations.GetLatestConversationAsync(type.Slug, Token))!;
            Assert.Equal("applied", proposal.Status);
            Assert.Equal(created, Assert.Single(proposal.Proposal!.Criteria).CriterionSlug);
        }

        await using (var scope = fixture.Services(owner, org))
        {
            var conversations = scope.GetRequiredService<IOpeningTypeConversations>();
            proposal = await conversations.RefineProposalAsync(
                type.Slug,
                proposal.Id,
                new(type.Version, proposal.Version, "Mention error handling; reuse only"),
                Token
            );
            modelCalls.AssertOnlyTheAssistantsOwnOpen();
            Assert.Equal(created, Assert.Single(proposal.Proposal!.Criteria).CriterionSlug);
            type = await conversations.ApplyProposalAsync(
                type.Slug,
                proposal.Id,
                new(type.Version, proposal.Version),
                Token
            );
            Assert.Equal(created, Assert.Single(type.Draft!.Criteria).CriterionSlug);
            Assert.Equal(
                1,
                (
                    await scope
                        .GetRequiredService<ICriteriaService>()
                        .ListAsync(new(), null, null, null, false, Token)
                ).TotalCount
            );
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpeningTypeConversation_ChangedTarget_RejectsEntireBatchWithoutCreatingDrafts(
        bool extend
    )
    {
        var (owner, org) = await Organization();
        await using var scope = fixture.Services(owner, org);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var existing = await criteria.CreateAsync(Token);
        existing = await criteria.SaveDraftAsync(
            existing.Slug,
            new(
                new(
                    "Engineering",
                    "Existing source.",
                    existing
                        .Draft!.Content.Levels.Select(level =>
                            level with
                            {
                                Description = "Existing evidence.",
                            }
                        )
                        .ToArray()
                ),
                "",
                existing.Version
            ),
            Token
        );
        var type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<IOpeningTypeConversations>();
        var proposal = await conversations.GenerateProposalAsync(
            type.Slug,
            new(
                type.Version,
                extend ? "Extend existing and create missing" : "Reuse existing and create missing"
            ),
            Token
        );
        Assert.Equal(2, proposal.Proposal!.Criteria.Count);
        await using (var other = fixture.Services(owner, org))
            await other
                .GetRequiredService<ICriteriaService>()
                .SaveDraftAsync(
                    existing.Slug,
                    new(
                        existing.Draft!.Content with
                        {
                            Name = "Human change",
                        },
                        "",
                        existing.Version
                    ),
                    Token
                );
        await using var applying = fixture.Services(owner, org);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            applying
                .GetRequiredService<IOpeningTypeConversations>()
                .ApplyProposalAsync(
                    type.Slug,
                    proposal.Id,
                    new(type.Version, proposal.Version),
                    Token
                )
        );
        await using var fresh = fixture.Services(owner, org);
        Assert.Equal(
            1,
            (
                await fresh
                    .GetRequiredService<ICriteriaService>()
                    .ListAsync(new(), null, null, null, false, Token)
            ).TotalCount
        );
        Assert.Empty(
            (await fresh.GetRequiredService<IOpeningTypesService>().GetAsync(type.Slug, Token))
                .Draft!
                .Criteria
        );
        Assert.Equal(
            "review",
            (
                await fresh
                    .GetRequiredService<IOpeningTypeConversations>()
                    .GetLatestConversationAsync(type.Slug, Token)
            )!.Status
        );
    }

    [Fact]
    public async Task OpeningTypeConversation_PublishedReconciliation_CreatesDraftAndBlocksPublication()
    {
        var (owner, org) = await Organization();
        await using var scope = fixture.Services(owner, org);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var existing = await criteria.CreateAsync(Token);
        var rubric = new CriterionDraft(
            "Testing",
            "Verify software behavior",
            CriterionRatingScales
                .Proficiency.Select(x => new RubricLevelDraft(
                    x.Key,
                    x.Label,
                    "Evidence for " + x.Label
                ))
                .ToArray()
        );
        existing = await criteria.SaveDraftAsync(
            existing.Slug,
            new(rubric, "Criterion background", existing.Version),
            Token
        );
        existing = await criteria.PublishAsync(existing.Slug, existing.Version, Token);
        var type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<IOpeningTypeConversations>();
        var proposal = await conversations.GenerateProposalAsync(
            type.Slug,
            new(type.Version, "Revise existing; reuse only"),
            Token
        );
        Assert.Equal(
            CriterionSuggestionAction.Revise,
            Assert.Single(proposal.Proposal!.Criteria).Action
        );
        type = await conversations.ApplyProposalAsync(
            type.Slug,
            proposal.Id,
            new(type.Version, proposal.Version),
            Token
        );
        Assert.Equal(2, Assert.Single(type.Draft!.Criteria).Revision);
        var revised = await criteria.GetAsync(existing.Slug, Token);
        Assert.Equal("Criterion background", revised.Draft!.Context);
        Assert.Equal(rubric.Description, revised.Published!.Content.Description);
        Assert.NotEqual(rubric.Description, revised.Draft.Content.Description);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            scope
                .GetRequiredService<IOpeningTypesService>()
                .PublishAsync(type.Slug, type.Version, Token)
        );
    }

    [Fact]
    public async Task OpeningTypeConversation_PendingDraftRevision_IsRejectedWithoutBusinessWrites()
    {
        var (owner, org) = await Organization();
        await using var scope = fixture.Services(owner, org);
        var existing = await scope.GetRequiredService<ICriteriaService>().CreateAsync(Token);
        var type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        fixture.InferenceClients.TransformOpeningTypeProposal = proposal =>
            proposal with
            {
                Criteria = proposal
                    .Criteria.Select(x =>
                        x.Action == CriterionSuggestionAction.Reuse
                            ? x with
                            {
                                Action = CriterionSuggestionAction.Revise,
                                Content = new(
                                    "Conflict",
                                    "Cannot overwrite",
                                    CriterionRatingScales
                                        .Proficiency.Select(l => new RubricLevelDraft(
                                            l.Key,
                                            l.Label,
                                            "Evidence for " + l.Label
                                        ))
                                        .ToArray()
                                ),
                            }
                            : x
                    )
                    .ToArray(),
            };
        try
        {
            await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                scope
                    .GetRequiredService<IOpeningTypeConversations>()
                    .GenerateProposalAsync(
                        type.Slug,
                        new(type.Version, "Reconcile existing"),
                        Token
                    )
            );
        }
        finally
        {
            fixture.InferenceClients.TransformOpeningTypeProposal = null;
        }

        await using var fresh = fixture.Services(owner, org);
        Assert.Equal(
            existing.Version,
            (
                await fresh.GetRequiredService<ICriteriaService>().GetAsync(existing.Slug, Token)
            ).Version
        );
        Assert.Empty(
            (await fresh.GetRequiredService<IOpeningTypesService>().GetAsync(type.Slug, Token))
                .Draft!
                .Criteria
        );
        Assert.Equal(
            "failed",
            (
                await fresh
                    .GetRequiredService<IOpeningTypeConversations>()
                    .GetLatestConversationAsync(type.Slug, Token)
            )!.Status
        );
    }

    [Fact]
    public async Task OpeningTypeConversation_FailedRefinement_PreservesSelectedNativeHeadAndProposal()
    {
        var (owner, org) = await Organization();
        await using var scope = fixture.Services(owner, org);
        var type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<IOpeningTypeConversations>();
        var proposal = await conversations.GenerateProposalAsync(
            type.Slug,
            new(type.Version, "Create a scope"),
            Token
        );
        var db = scope.GetRequiredService<HiringDbContext>();
        var count = await db.Set<Gloaming.Agents.Workflows.EntityFrameworkCore.AgentCheckpoint>()
            .CountAsync(Token);
        fixture.InferenceClients.BeforeResponse = _ =>
            throw new InvalidOperationException("Private provider failure");
        try
        {
            await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                conversations.RefineProposalAsync(
                    type.Slug,
                    proposal.Id,
                    new(type.Version, proposal.Version, "Refine"),
                    Token
                )
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var fresh = fixture.Services(owner, org);
        var retained = (
            await fresh
                .GetRequiredService<IOpeningTypeConversations>()
                .GetLatestConversationAsync(type.Slug, Token)
        )!;
        Assert.Equal(proposal.Proposal!.Name, retained.Proposal!.Name);
        Assert.Equal(
            count,
            await fresh
                .GetRequiredService<HiringDbContext>()
                .Set<Gloaming.Agents.Workflows.EntityFrameworkCore.AgentCheckpoint>()
                .CountAsync(Token)
        );
        Assert.Equal("failed", retained.Messages[^1].Text);
        var recovered = await fresh
            .GetRequiredService<IOpeningTypeConversations>()
            .RefineProposalAsync(
                type.Slug,
                retained.Id,
                new(type.Version, retained.Version, "Retry"),
                Token
            );
        Assert.Equal("review", recovered.Status);
    }

    [Fact]
    public async Task OpeningTypeConversation_RevokedCriterionMaintenance_RejectsApplyWithoutInference()
    {
        var (owner, org) = await Organization();
        await using var scope = fixture.Services(owner, org);
        var type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<IOpeningTypeConversations>();
        var proposal = await conversations.GenerateProposalAsync(
            type.Slug,
            new(type.Version, "Create scope"),
            Token
        );
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(owner, new(HiringPermissions.View, true, 0), Token);
        await permissions.ChangeAsync(owner, new(HiringPermissions.Maintain, false, 1), Token);
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            conversations.ApplyProposalAsync(
                type.Slug,
                proposal.Id,
                new(type.Version, proposal.Version),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpeningTypeConversation_DifferentOwnerOrTenant_DeniesPrivateProposalAccess(
        bool sameOrganization
    )
    {
        var (owner, org) = await Organization();
        await using var scope = fixture.Services(owner, org);
        var type = await scope.GetRequiredService<IOpeningTypesService>().CreateAsync(Token);
        var proposal = await scope
            .GetRequiredService<IOpeningTypeConversations>()
            .GenerateProposalAsync(
                type.Slug,
                new(type.Version, "Private authoring instruction"),
                Token
            );
        var (other, otherOrg) = sameOrganization
            ? ((await fixture.Account("type-author-" + Guid.NewGuid())).Id, org)
            : await Organization();
        if (sameOrganization)
        {
            await using var connection = new Npgsql.NpgsqlConnection(fixture.SetupConnectionString);
            await connection.OpenAsync(Token);
            await using var command = new Npgsql.NpgsqlCommand(
                "INSERT INTO access.memberships (\"OrganizationId\", \"UserId\", \"IsActive\", \"CanAdminister\", \"CanManageBusinessGrants\", \"Version\", \"AdmittedAt\") VALUES (@org, @user, true, false, false, 1, now())",
                connection
            );
            command.Parameters.AddWithValue("org", org);
            command.Parameters.AddWithValue("user", other);
            await command.ExecuteNonQueryAsync(Token);
            var permissions = scope.GetRequiredService<IBusinessPermissions>();
            await permissions.ChangeAsync(other, new(HiringPermissions.Maintain, true, 0), Token);
            await permissions.ChangeAsync(
                other,
                new(OpeningTypePermissions.Maintain, true, 0),
                Token
            );
        }

        await using var foreign = fixture.Services(other, otherOrg);
        var conversations = foreign.GetRequiredService<IOpeningTypeConversations>();
        if (sameOrganization)
            Assert.Null(await conversations.GetLatestConversationAsync(type.Slug, Token));
        else
            await Assert.ThrowsAsync<OpeningTypeNotFoundException>(() =>
                conversations.GetLatestConversationAsync(type.Slug, Token)
            );
        var calls = fixture.InferenceClients.Calls;
        await Assert.ThrowsAsync<OpeningTypeNotFoundException>(() =>
            conversations.ApplyProposalAsync(
                type.Slug,
                proposal.Id,
                new(type.Version, proposal.Version),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
    }
}
