using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OpeningsTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<(
        Guid Owner,
        Guid Organization,
        string Criterion,
        string Type
    )> PrepareAsync()
    {
        var (owner, organization) = await new HiringCriteriaTests(fixture).Organization();
        await using var scope = fixture.Services(owner, organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(owner, new(OpeningTypePermissions.Maintain, true, 0), Token);
        await permissions.ChangeAsync(owner, new(OpeningPermissions.Maintain, true, 0), Token);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.CreateAsync(Token);
        criterion = await criteria.SaveDraftAsync(
            criterion.Slug,
            new(
                new(
                    "Testing",
                    "Observable testing",
                    CriterionRatingScales
                        .Proficiency.Select(x => new RubricLevelDraft(
                            x.Key,
                            x.Label,
                            "Evidence for " + x.Label
                        ))
                        .ToArray()
                ),
                "Library notes",
                criterion.Version
            ),
            Token
        );
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var type = await types.CreateAsync(Token);
        type = await types.SaveDraftAsync(
            type.Slug,
            new(
                new("Backend", "Reusable scope", "Type notes", [new(criterion.Slug, 1)]),
                type.Version
            ),
            Token
        );
        return (owner, organization, criterion.Slug, type.Slug);
    }

    private static async Task<OpeningDetail> CreateAsync(IServiceProvider scope, string type)
    {
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await service.CreateAsync(Token);
        return await service.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Name = "Engineer",
                    Description = "Project work",
                    BackgroundNotes = "Saved opening context",
                    OpeningType = new(type, 1),
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
    }

    [Fact]
    public async Task OpeningConversation_UnsupportedDefinition_RefusesBeforeReadingItsPayloadOrCallingProvider()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await CreateAsync(scope, data.Type);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(opening.Version, opening.SourceVersion, "Improve description only."),
                    Token
                );
            await scope
                .GetRequiredService<HiringDbContext>()
                .Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE hiring.opening_conversations SET \"WorkflowVersion\" = 'unsupported', \"CatalogueJson\" = '{{}}'::jsonb WHERE \"OrganizationId\" = {data.Organization} AND \"Id\" = {conversation.Id}",
                    Token
                );
        }

        var calls = fixture.InferenceClients.Calls;
        await using var reader = fixture.Services(data.Owner, data.Organization);
        var service = reader.GetRequiredService<IOpeningConversations>();
        Assert.Null(await service.GetLatestConversationAsync(opening.Slug, Token));
        await Assert.ThrowsAsync<OpeningNotFoundException>(() =>
            service.ApplyProposalAsync(
                opening.Slug,
                conversation.Id,
                new(opening.Version, conversation.Version),
                Token
            )
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
    }

    [Fact]
    public async Task OpeningScope_RefineAndApply_CreatesMissingDraftOnceWithoutChangingType()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        long typeVersion;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
            typeVersion = (
                await scope.GetRequiredService<IOpeningTypesService>().GetAsync(data.Type, Token)
            ).Version;
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(
                        opening.Version,
                        opening.SourceVersion,
                        "infer scope and cover AI Engineering"
                    ),
                    Token
                );
            Assert.Equal(
                CriterionSuggestionAction.Create,
                Assert.Single(conversation.Proposal!.Scope!.AdditionalCriteria).Criterion.Action
            );
            Assert.Null(
                (await scope.GetRequiredService<IOpeningsService>().GetAsync(opening.Slug, Token))
                    .Draft
                    .OpeningType
            );
            Assert.Equal(
                1,
                (
                    await scope
                        .GetRequiredService<ICriteriaService>()
                        .ListAsync(new(0, 25), null, null, null, false, Token)
                ).TotalCount
            );
        }
        // A new DI scope reconstructs native tools, history and the pending review from persistence.
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningConversations>();
            conversation = await service.RefineProposalAsync(
                opening.Slug,
                conversation.Id,
                new(
                    opening.Version,
                    opening.SourceVersion,
                    conversation.Version,
                    "infer scope; retain AI Engineering"
                ),
                Token
            );
            var calls = fixture.InferenceClients.Calls;
            opening = await service.ApplyProposalAsync(
                opening.Slug,
                conversation.Id,
                new(opening.Version, conversation.Version),
                Token
            );
            Assert.Equal(calls, fixture.InferenceClients.Calls);
            Assert.Equal(data.Type, opening.Draft.OpeningType!.Slug);
            var created = Assert.Single(opening.Draft.AdditionalCriteria);
            var criterion = await scope
                .GetRequiredService<ICriteriaService>()
                .GetAsync(created.CriterionSlug, Token);
            Assert.Equal("AI Engineering", criterion.Draft!.Content.Name);
            Assert.Null(criterion.Published);
            Assert.Equal(
                typeVersion,
                (
                    await scope
                        .GetRequiredService<IOpeningTypesService>()
                        .GetAsync(data.Type, Token)
                ).Version
            );
            Assert.False((await service.GetLatestConversationAsync(opening.Slug, Token))!.IsStale);
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningConversations>();
            conversation = (await service.GetLatestConversationAsync(opening.Slug, Token))!;
            Assert.Equal(
                CriterionSuggestionAction.Reuse,
                Assert.Single(conversation.Proposal!.Scope!.AdditionalCriteria).Criterion.Action
            );
            var permissions = scope.GetRequiredService<IBusinessPermissions>();
            await permissions.ChangeAsync(data.Owner, new(HiringPermissions.View, true, 0), Token);
            await permissions.ChangeAsync(
                data.Owner,
                new(HiringPermissions.Maintain, false, 1),
                Token
            );
            conversation = await service.RefineProposalAsync(
                opening.Slug,
                conversation.Id,
                new(
                    opening.Version,
                    opening.SourceVersion,
                    conversation.Version,
                    "infer scope; retain AI Engineering"
                ),
                Token
            );
            Assert.Equal(
                CriterionSuggestionAction.Reuse,
                Assert.Single(conversation.Proposal!.Scope!.AdditionalCriteria).Criterion.Action
            );
            opening = await service.ApplyProposalAsync(
                opening.Slug,
                conversation.Id,
                new(opening.Version, conversation.Version),
                Token
            );
            Assert.Single(opening.Draft.AdditionalCriteria);
            Assert.Equal(
                2,
                (
                    await scope
                        .GetRequiredService<ICriteriaService>()
                        .ListAsync(new(0, 25), null, null, null, false, Token)
                ).TotalCount
            );
        }
    }

    [Fact]
    public async Task OpeningScope_DefaultScaleChanges_ApplyRetainsGenerationScale()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var defaults = scope.GetRequiredService<ICriterionDefaults>();
            await defaults.SaveAsync(
                new(0, [new("learning", "Learning"), new("practicing", "Practicing")]),
                Token
            );
            opening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(
                        opening.Version,
                        opening.SourceVersion,
                        "infer scope and cover AI Engineering"
                    ),
                    Token
                );
            await defaults.SaveAsync(
                new(1, [new("novice", "Novice"), new("advanced", "Advanced")]),
                Token
            );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await scope
                .GetRequiredService<IOpeningConversations>()
                .ApplyProposalAsync(
                    opening.Slug,
                    conversation.Id,
                    new(opening.Version, conversation.Version),
                    Token
                );
            var criterion = await scope
                .GetRequiredService<ICriteriaService>()
                .GetAsync(Assert.Single(opening.Draft.AdditionalCriteria).CriterionSlug, Token);
            Assert.Equal(
                ["learning", "practicing"],
                criterion.Draft!.Content.Levels.Select(x => x.Key)
            );
        }
    }

    [Fact]
    public async Task OpeningScope_FailedNativeResume_RollsBackCreatedCriterionAndOpening()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(
                        opening.Version,
                        opening.SourceVersion,
                        "infer scope and cover AI Engineering"
                    ),
                    Token
                );
            await scope
                .GetRequiredService<HiringDbContext>()
                .Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE hiring.opening_conversations SET \"CheckpointId\" = 'missing-checkpoint' WHERE \"OrganizationId\" = {data.Organization} AND \"Id\" = {conversation.Id}",
                    Token
                );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            await Assert.ThrowsAnyAsync<Exception>(() =>
                scope
                    .GetRequiredService<IOpeningConversations>()
                    .ApplyProposalAsync(
                        opening.Slug,
                        conversation.Id,
                        new(opening.Version, conversation.Version),
                        Token
                    )
            );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            Assert.Null(
                (await scope.GetRequiredService<IOpeningsService>().GetAsync(opening.Slug, Token))
                    .Draft
                    .OpeningType
            );
            Assert.Equal(
                1,
                (
                    await scope
                        .GetRequiredService<ICriteriaService>()
                        .ListAsync(new(0, 25), null, null, null, false, Token)
                ).TotalCount
            );
            Assert.Equal(
                "review",
                (
                    await scope
                        .GetRequiredService<IOpeningConversations>()
                        .GetLatestConversationAsync(opening.Slug, Token)
                )!.Status
            );
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpeningScope_ChangedTypeOrRubric_RejectsApplyWithoutCreatingDraft(
        bool changeCriterion
    )
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(
                        opening.Version,
                        opening.SourceVersion,
                        "infer scope and cover AI Engineering"
                    ),
                    Token
                );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            if (changeCriterion)
            {
                var service = scope.GetRequiredService<ICriteriaService>();
                var criterion = await service.GetAsync(data.Criterion, Token);
                await service.SaveDraftAsync(
                    criterion.Slug,
                    new(
                        criterion.Draft!.Content with
                        {
                            Description = "Changed source rubric",
                        },
                        "",
                        criterion.Version
                    ),
                    Token
                );
            }
            else
            {
                var service = scope.GetRequiredService<IOpeningTypesService>();
                var type = await service.GetAsync(data.Type, Token);
                await service.SaveDraftAsync(
                    type.Slug,
                    new(type.Draft!.Content with { Description = "Changed scope" }, type.Version),
                    Token
                );
            }
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            await Assert.ThrowsAsync<HiringConflictException>(() =>
                scope
                    .GetRequiredService<IOpeningConversations>()
                    .ApplyProposalAsync(
                        opening.Slug,
                        conversation.Id,
                        new(opening.Version, conversation.Version),
                        Token
                    )
            );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            Assert.Equal(
                1,
                (
                    await scope
                        .GetRequiredService<ICriteriaService>()
                        .ListAsync(new(0, 25), null, null, null, false, Token)
                ).TotalCount
            );
            Assert.Null(
                (await scope.GetRequiredService<IOpeningsService>().GetAsync(opening.Slug, Token))
                    .Draft
                    .OpeningType
            );
        }
    }

    [Fact]
    public async Task OpeningScope_WithoutCriterionMaintenance_RejectsDraftCreationAtomically()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var opening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
        var conversations = scope.GetRequiredService<IOpeningConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            opening.Slug,
            new(opening.Version, opening.SourceVersion, "infer scope and cover AI Engineering"),
            Token
        );
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(data.Owner, new(HiringPermissions.View, true, 0), Token);
        await permissions.ChangeAsync(data.Owner, new(HiringPermissions.Maintain, false, 1), Token);
        await using var restricted = fixture.Services(data.Owner, data.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            restricted
                .GetRequiredService<IOpeningConversations>()
                .ApplyProposalAsync(
                    opening.Slug,
                    conversation.Id,
                    new(opening.Version, conversation.Version),
                    Token
                )
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpeningRevisionOverride_SaveAndAssistedAdoption_PreservesLocalSelectionAndSupportsReset(
        bool inferScope
    )
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        long typeVersion;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var criteria = scope.GetRequiredService<ICriteriaService>();
            var criterion = await criteria.GetAsync(data.Criterion, Token);
            criterion = await criteria.PublishAsync(data.Criterion, criterion.Version, Token);
            criterion = await criteria.ReviseAsync(data.Criterion, criterion.Version, Token);
            criterion = await criteria.SaveDraftAsync(
                data.Criterion,
                new(
                    criterion.Draft!.Content with
                    {
                        Description = "Updated testing rubric",
                    },
                    "",
                    criterion.Version
                ),
                Token
            );
            await criteria.PublishAsync(data.Criterion, criterion.Version, Token);
            typeVersion = (
                await scope.GetRequiredService<IOpeningTypesService>().GetAsync(data.Type, Token)
            ).Version;
            opening = await CreateAsync(scope, data.Type);
            var service = scope.GetRequiredService<IOpeningsService>();
            opening = await service.SaveDraftAsync(
                opening.Slug,
                new(
                    opening.Draft with
                    {
                        Requirements =
                        [
                            new(
                                data.Criterion,
                                "strong",
                                OpeningPriority.High,
                                "Preserve expectations",
                                false
                            )
                            {
                                RevisionOverride = 2,
                            },
                        ],
                    },
                    opening.Version,
                    opening.SourceVersion
                ),
                Token
            );
            Assert.Equal(2, Assert.Single(opening.Source.Criteria).Revision);
            Assert.True(opening.Source.Criteria[0].IsInherited);
            Assert.Equal(
                1,
                Assert.Single((await CreateAsync(scope, data.Type)).Source.Criteria).Revision
            );
            await Assert.ThrowsAsync<CriterionNotFoundException>(() =>
                service.SaveDraftAsync(
                    opening.Slug,
                    new(
                        opening.Draft with
                        {
                            Requirements =
                            [
                                opening.Draft.Requirements[0] with
                                {
                                    RevisionOverride = 999,
                                },
                            ],
                        },
                        opening.Version,
                        opening.SourceVersion
                    ),
                    Token
                )
            );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningsService>();
            opening = await service.GetAsync(opening.Slug, Token);
            Assert.Equal(2, Assert.Single(opening.Draft.Requirements).RevisionOverride);
            var conversations = scope.GetRequiredService<IOpeningConversations>();
            var conversation = await conversations.GenerateProposalAsync(
                opening.Slug,
                new(
                    opening.Version,
                    opening.SourceVersion,
                    inferScope
                        ? "infer scope and cover AI Engineering"
                        : "Set Strong targets and High priority."
                ),
                Token
            );
            opening = await conversations.ApplyProposalAsync(
                opening.Slug,
                conversation.Id,
                new(opening.Version, conversation.Version),
                Token
            );
            Assert.Equal(
                2,
                opening
                    .Draft.Requirements.Single(x => x.CriterionSlug == data.Criterion)
                    .RevisionOverride
            );
            Assert.Equal(
                2,
                opening.Source.Criteria.Single(x => x.CriterionSlug == data.Criterion).Revision
            );
            Assert.Equal(
                typeVersion,
                (
                    await scope
                        .GetRequiredService<IOpeningTypesService>()
                        .GetAsync(data.Type, Token)
                ).Version
            );
            opening = await service.SaveDraftAsync(
                opening.Slug,
                new(
                    opening.Draft with
                    {
                        Requirements = opening
                            .Draft.Requirements.Select(x => x with { RevisionOverride = null })
                            .ToArray(),
                    },
                    opening.Version,
                    opening.SourceVersion
                ),
                Token
            );
            Assert.Equal(
                1,
                opening.Source.Criteria.Single(x => x.CriterionSlug == data.Criterion).Revision
            );
        }
    }

    [Fact]
    public async Task Openings_TailoredRequirements_PreserveLibraryAndAttributedHistory()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await CreateAsync(scope, data.Type);
        var original = await scope
            .GetRequiredService<ICriteriaService>()
            .GetAsync(data.Criterion, Token);
        opening = await service.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Requirements =
                    [
                        new(
                            data.Criterion,
                            "strong",
                            OpeningPriority.High,
                            "Project-specific evidence",
                            true
                        ),
                    ],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        Assert.True(Assert.Single(opening.Draft.Requirements).IsExcluded);
        Assert.False(opening.Source.TypeIsPublished);
        Assert.Equal(
            original.Version,
            (
                await scope.GetRequiredService<ICriteriaService>().GetAsync(data.Criterion, Token)
            ).Version
        );
        Assert.Contains((await service.GetHistoryAsync(opening.Slug, new(), Token)).Items, x =>
            x.Action == "opening.draft-saved" && x.ActorId == data.Owner.ToString("D")
        );
        Assert.Single((await service.ListAsync(new(), "Engineer", "name", false, Token)).Items);
        Assert.Empty((await service.ListAsync(new(), "%", "name", false, Token)).Items);
    }

    [Fact]
    public async Task Openings_DraftSourceChange_RejectsOldSourceVersionAndKeepsHumanText()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
            opening = await CreateAsync(scope, data.Type);
        await ChangeCriterionAsync(data.Owner, data.Organization, data.Criterion);
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var service = fresh.GetRequiredService<IOpeningsService>();
        var current = await service.GetAsync(opening.Slug, Token);
        Assert.Equal(opening.Version, current.Version);
        Assert.NotEqual(opening.SourceVersion, current.SourceVersion);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveDraftAsync(
                opening.Slug,
                new(
                    opening.Draft with
                    {
                        Name = "Stale edit",
                    },
                    opening.Version,
                    opening.SourceVersion
                ),
                Token
            )
        );
        Assert.Equal("Engineer", (await service.GetAsync(opening.Slug, Token)).Draft.Name);
    }

    [Fact]
    public async Task OpeningConversation_RefineAfterRestoration_AdoptsWithoutChangingSourcesOrBackgroundNotes()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await CreateAsync(scope, data.Type);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(
                        opening.Version,
                        opening.SourceVersion,
                        "Set Strong targets and High priority."
                    ),
                    Token
                );
            Assert.Empty(
                (await scope.GetRequiredService<IOpeningsService>().GetAsync(opening.Slug, Token))
                    .Draft
                    .Requirements
            );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningConversations>();
            conversation = await service.RefineProposalAsync(
                opening.Slug,
                conversation.Id,
                new(
                    opening.Version,
                    opening.SourceVersion,
                    conversation.Version,
                    "Set Strong targets and High priority, preserve background notes."
                ),
                Token
            );
            Assert.Equal(2, conversation.Messages.Count(x => x.Role == "user"));
            var before = fixture.InferenceClients.Calls;
            opening = await service.ApplyProposalAsync(
                opening.Slug,
                conversation.Id,
                new(opening.Version, conversation.Version),
                Token
            );
            Assert.Equal(before, fixture.InferenceClients.Calls);
            Assert.Equal("strong", Assert.Single(opening.Draft.Requirements).TargetLevelKey);
            Assert.Equal(OpeningPriority.High, opening.Draft.Requirements[0].Priority);
            Assert.Equal("Saved opening context", opening.Draft.BackgroundNotes);
            Assert.Equal(
                "Library notes",
                (await scope.GetRequiredService<ICriteriaService>().GetAsync(data.Criterion, Token))
                    .Draft!
                    .Context
            );
            Assert.Equal(
                "applied",
                (await service.GetLatestConversationAsync(opening.Slug, Token))!.Status
            );
        }
    }

    [Fact]
    public async Task OpeningRefinement_UnlinkedTypeRubric_StartsFreshWorkingHistory()
    {
        var data = await PrepareAsync();
        const string unlinked = "Evidence for ";
        const string firstInstruction = "Set Strong targets and High priority.";
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await CreateAsync(scope, data.Type);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(opening.Version, opening.SourceVersion, firstInstruction),
                    Token
                );
            Assert.Contains(fixture.InferenceClients.Requests.Last(), message =>
                message.Text.Contains(unlinked, StringComparison.Ordinal)
            );
            Assert.NotEmpty(conversation.Proposal!.Requirements);

            // Unlinking the Opening type removes its rubric from the Opening's sources.
            opening = await scope
                .GetRequiredService<IOpeningsService>()
                .SaveDraftAsync(
                    opening.Slug,
                    new(
                        opening.Draft with
                        {
                            OpeningType = null,
                        },
                        opening.Version,
                        opening.SourceVersion
                    ),
                    Token
                );
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var conversations = fresh.GetRequiredService<IOpeningConversations>();
        const string restartInstruction = "Improve description only.";
        var before = fixture.InferenceClients.Calls;
        var refined = await conversations.RefineProposalAsync(
            opening.Slug,
            conversation.Id,
            new(opening.Version, opening.SourceVersion, conversation.Version, restartInstruction),
            Token
        );

        var restarted = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.StartsFreshTurn(restarted, unlinked, firstInstruction);
        Assert.Null(ReadInput(restarted[^1]).PreviousProposal);
        Assert.Empty(refined.Proposal!.Requirements);
        Assert.Contains(refined.Messages, message => message.Text == firstInstruction);

        // Unchanged sources keep the conversation's working history and latest proposal.
        before = fixture.InferenceClients.Calls;
        await conversations.RefineProposalAsync(
            opening.Slug,
            refined.Id,
            new(
                opening.Version,
                opening.SourceVersion,
                refined.Version,
                "Shorten the description."
            ),
            Token
        );

        var resumed = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.DoesNotContain(resumed[0], message =>
            message.Text.Contains(unlinked, StringComparison.Ordinal)
        );
        Assert.NotNull(ReadInput(resumed[^1]).PreviousProposal);

        static OpeningDraftInput ReadInput(Microsoft.Extensions.AI.ChatMessage[] request) =>
            System.Text.Json.JsonSerializer.Deserialize<OpeningDraftInput>(
                request.Last(message => message.Role == Microsoft.Extensions.AI.ChatRole.User).Text,
                System.Text.Json.JsonSerializerOptions.Web
            )!;
    }

    [Fact]
    public async Task OpeningRefinement_AfterApplyChangedSources_StartsFreshWorkingHistory()
    {
        var data = await PrepareAsync();
        const string firstInstruction = "infer scope and cover AI Engineering";
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IOpeningConversations>();
            opening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
            conversation = await service.GenerateProposalAsync(
                opening.Slug,
                new(opening.Version, opening.SourceVersion, firstInstruction),
                Token
            );
            var before = opening.SourceVersion;
            opening = await service.ApplyProposalAsync(
                opening.Slug,
                conversation.Id,
                new(opening.Version, conversation.Version),
                Token
            );
            Assert.NotEqual(before, opening.SourceVersion);
            conversation = (await service.GetLatestConversationAsync(opening.Slug, Token))!;
            Assert.False(conversation.IsStale);
        }

        // Apply changed the Opening's sources, so the earlier turns no longer match the current selection.
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var conversations = fresh.GetRequiredService<IOpeningConversations>();
        const string restartInstruction = "infer scope; retain AI Engineering";
        var calls = fixture.InferenceClients.Calls;
        var refined = await conversations.RefineProposalAsync(
            opening.Slug,
            conversation.Id,
            new(opening.Version, opening.SourceVersion, conversation.Version, restartInstruction),
            Token
        );

        var restarted = fixture.InferenceClients.Requests.Skip(calls).ToArray();
        RefinementContextAssertions.StartsFreshTurn(restarted, firstInstruction);
        Assert.Null(ReadInput(restarted[0]).PreviousProposal);
        Assert.Equal(
            CriterionSuggestionAction.Reuse,
            Assert.Single(refined.Proposal!.Scope!.AdditionalCriteria).Criterion.Action
        );

        // An Apply that keeps the sources keeps the working history.
        opening = await conversations.ApplyProposalAsync(
            opening.Slug,
            refined.Id,
            new(opening.Version, refined.Version),
            Token
        );
        refined = (await conversations.GetLatestConversationAsync(opening.Slug, Token))!;
        calls = fixture.InferenceClients.Calls;
        await conversations.RefineProposalAsync(
            opening.Slug,
            refined.Id,
            new(opening.Version, opening.SourceVersion, refined.Version, "infer scope; keep it"),
            Token
        );

        var resumed = fixture.InferenceClients.Requests.Skip(calls).ToArray();
        RefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.NotNull(ReadInput(resumed[0]).PreviousProposal);

        static OpeningDraftInput ReadInput(Microsoft.Extensions.AI.ChatMessage[] request) =>
            System.Text.Json.JsonSerializer.Deserialize<OpeningDraftInput>(
                request.Last(message => message.Role == Microsoft.Extensions.AI.ChatRole.User).Text,
                System.Text.Json.JsonSerializerOptions.Web
            )!;
    }

    [Fact]
    public async Task OpeningConversation_ChangedSourceAfterGeneration_RejectsAdoptionWithoutAdvancingHead()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await CreateAsync(scope, data.Type);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(opening.Version, opening.SourceVersion, "Strong targets"),
                    Token
                );
        }

        await ChangeCriterionAsync(data.Owner, data.Organization, data.Criterion);
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var service = fresh.GetRequiredService<IOpeningConversations>();
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.ApplyProposalAsync(
                opening.Slug,
                conversation.Id,
                new(opening.Version, conversation.Version),
                Token
            )
        );
        var retained = (await service.GetLatestConversationAsync(opening.Slug, Token))!;
        Assert.True(retained.IsStale);
        Assert.Equal(
            "Observable testing",
            Assert.Single(retained.ProposalSource!.Criteria).Content.Description
        );
        Assert.Equal(
            "Updated source",
            Assert
                .Single(
                    (
                        await fresh
                            .GetRequiredService<IOpeningsService>()
                            .GetAsync(opening.Slug, Token)
                    )
                        .Source
                        .Criteria
                )
                .Content.Description
        );
        Assert.Equal(conversation.Version, retained.Version);
        Assert.Empty(
            (await fresh.GetRequiredService<IOpeningsService>().GetAsync(opening.Slug, Token))
                .Draft
                .Requirements
        );
    }

    [Fact]
    public async Task Openings_UnlinkedDraftAndDetachedOverrides_AreRetainedThroughAssistance()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await SaveRequirementAsync(
            service,
            await CreateAsync(scope, data.Type),
            new(data.Criterion, "strong", null, "Human text", false)
        );
        // Unlinking keeps the requirement as a detached setting.
        opening = await service.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Name = "Early draft",
                    OpeningType = null,
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        var conversations = scope.GetRequiredService<IOpeningConversations>();
        var proposal = await conversations.GenerateProposalAsync(
            opening.Slug,
            new(opening.Version, opening.SourceVersion, "Improve description only"),
            Token
        );
        opening = await conversations.ApplyProposalAsync(
            opening.Slug,
            proposal.Id,
            new(opening.Version, proposal.Version),
            Token
        );
        Assert.Equal("Human text", Assert.Single(opening.Draft.Requirements).AssessmentNotes);
        Assert.Null(opening.Draft.OpeningType);
    }

    [Fact]
    public async Task Openings_TenantAndPermissionBoundaries_RejectUnauthorizedAccess()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
            opening = await CreateAsync(scope, data.Type);
        var other = await PrepareAsync();
        await using (var scope = fixture.Services(other.Owner, other.Organization))
            await Assert.ThrowsAsync<OpeningNotFoundException>(() =>
                scope.GetRequiredService<IOpeningsService>().GetAsync(opening.Slug, Token)
            );
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var permissions = scope.GetRequiredService<IBusinessPermissions>();
            await permissions.ChangeAsync(data.Owner, new(OpeningPermissions.View, true, 0), Token);
            await permissions.ChangeAsync(
                data.Owner,
                new(OpeningPermissions.Maintain, false, 1),
                Token
            );
        }

        await using var reader = fixture.Services(data.Owner, data.Organization);
        Assert.Equal(
            opening.Slug,
            (await reader.GetRequiredService<IOpeningsService>().GetAsync(opening.Slug, Token)).Slug
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reader.GetRequiredService<IOpeningsService>().CreateAsync(Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reader
                .GetRequiredService<IOpeningConversations>()
                .GetLatestConversationAsync(opening.Slug, Token)
        );
    }

    [Fact]
    public async Task Openings_NewTypeRevision_RequiresExplicitAdoption()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.GetAsync(data.Criterion, Token);
        await criteria.PublishAsync(criterion.Slug, criterion.Version, Token);
        var types = scope.GetRequiredService<IOpeningTypesService>();
        var type = await types.GetAsync(data.Type, Token);
        type = await types.PublishAsync(type.Slug, type.Version, Token);
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await CreateAsync(scope, data.Type);
        var sourceVersion = opening.SourceVersion;
        type = await types.ReviseAsync(type.Slug, type.Version, Token);
        type = await types.SaveDraftAsync(
            type.Slug,
            new(type.Draft!.Content with { Name = "New type scope" }, type.Version),
            Token
        );
        var unchanged = await service.GetAsync(opening.Slug, Token);
        Assert.Equal(sourceVersion, unchanged.SourceVersion);
        Assert.Equal(1, unchanged.Draft.OpeningType!.Revision);
        opening = await service.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    OpeningType = new(data.Type, 2),
                },
                opening.Version,
                sourceVersion
            ),
            Token
        );
        Assert.Equal("New type scope", opening.Source.TypeName);
        Assert.Equal(2, opening.Source.TypeRevision);
    }

    [Fact]
    public async Task OpeningConversation_FailedRefinement_PreservesCommittedProposalAndCheckpoint()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        string? head;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await CreateAsync(scope, data.Type);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(opening.Version, opening.SourceVersion, "Strong targets"),
                    Token
                );
            head = await scope
                .GetRequiredService<HiringDbContext>()
                .Database.SqlQuery<string>(
                    $"SELECT \"CheckpointId\" AS \"Value\" FROM hiring.opening_conversations WHERE \"OrganizationId\" = {data.Organization} AND \"Id\" = {conversation.Id}"
                )
                .SingleAsync(Token);
        }

        fixture.InferenceClients.BeforeResponse = _ =>
            throw new AuthoringUnavailableException("inference.failed");
        try
        {
            await using var scope = fixture.Services(data.Owner, data.Organization);
            await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                scope
                    .GetRequiredService<IOpeningConversations>()
                    .RefineProposalAsync(
                        opening.Slug,
                        conversation.Id,
                        new(
                            opening.Version,
                            opening.SourceVersion,
                            conversation.Version,
                            "Preserve this pending instruction"
                        ),
                        Token
                    )
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var retained = (
            await fresh
                .GetRequiredService<IOpeningConversations>()
                .GetLatestConversationAsync(opening.Slug, Token)
        )!;
        Assert.Equal(conversation.Proposal!.Description, retained.Proposal!.Description);
        Assert.Equal(
            head,
            await fresh
                .GetRequiredService<HiringDbContext>()
                .Database.SqlQuery<string>(
                    $"SELECT \"CheckpointId\" AS \"Value\" FROM hiring.opening_conversations WHERE \"OrganizationId\" = {data.Organization} AND \"Id\" = {conversation.Id}"
                )
                .SingleAsync(Token)
        );
        Assert.Contains(retained.Messages, x => x.Role == "activity" && x.Text == "failed");
        Assert.Contains(retained.Messages, x =>
            x.Role == "user" && x.Text == "Preserve this pending instruction"
        );
    }

    [Fact]
    public async Task OpeningConversation_BusySource_RejectsApplyWithoutBusinessWrites()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await CreateAsync(scope, data.Type);
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(opening.Version, opening.SourceVersion, "Strong targets"),
                    Token
                );
        }

        await using var editing = fixture.Services(data.Owner, data.Organization);
        var db = editing.GetRequiredService<HiringDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(Token);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM hiring.criteria WHERE \"OrganizationId\" = {data.Organization} AND \"Slug\" = {data.Criterion} FOR UPDATE NOWAIT",
            Token
        );
        await using var applying = fixture.Services(data.Owner, data.Organization);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            applying
                .GetRequiredService<IOpeningConversations>()
                .ApplyProposalAsync(
                    opening.Slug,
                    conversation.Id,
                    new(opening.Version, conversation.Version),
                    Token
                )
        );
        await transaction.RollbackAsync(Token);
        Assert.Empty(
            (await applying.GetRequiredService<IOpeningsService>().GetAsync(opening.Slug, Token))
                .Draft
                .Requirements
        );
    }

    [Fact]
    public async Task OpeningHistory_RevokedSourceViewing_DeniesSnapshotAccess()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await CreateAsync(scope, data.Type);
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(data.Owner, new(OpeningTypePermissions.Maintain, false, 1), Token);
        }

        await using var reader = fixture.Services(data.Owner, data.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            reader
                .GetRequiredService<IOpeningsService>()
                .GetHistoryAsync(opening.Slug, new(), Token)
        );
    }

    [Fact]
    public async Task OpeningConversation_AllowanceFailure_PreservesSpecificPolicyCode()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var opening = await CreateAsync(scope, data.Type);
        fixture.InferenceClients.BeforeResponse = _ =>
            throw new InferenceAllowanceException("inference.installation-token-limit");
        try
        {
            var error = await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                scope
                    .GetRequiredService<IOpeningConversations>()
                    .GenerateProposalAsync(
                        opening.Slug,
                        new(opening.Version, opening.SourceVersion, "Improve description only"),
                        Token
                    )
            );
            Assert.Equal("inference.installation-token-limit", error.Code);
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }
    }

    [Fact]
    public async Task OpeningTargets_ChangedTargetOutsideEffectiveRubric_RejectsSaveWithoutChange()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await ReviseRubricAsync(scope, data.Criterion, "expert", "principal");
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await CreateAsync(scope, data.Type);
        OpeningRequirementDraft[] invalid =
        [
            new(data.Criterion, "missing", null, "", false),
            // The type default rubric has this key, but the saved override selects revision 2.
            new(data.Criterion, "expert", null, "", false) { RevisionOverride = 2 },
            // Only the unselected revision 2 has this key.
            new(data.Criterion, "principal", null, "", false),
            // A criterion outside the Opening's scope has no rubric to resolve a target against.
            new("unscoped-criterion", "strong", null, "", false),
        ];

        foreach (var requirement in invalid)
        {
            var error = await Assert.ThrowsAsync<HiringValidationException>(() =>
                service.SaveDraftAsync(
                    opening.Slug,
                    new(
                        opening.Draft with
                        {
                            Requirements = [requirement],
                        },
                        opening.Version,
                        opening.SourceVersion
                    ),
                    Token
                )
            );
            Assert.Equal("hiring.opening.target-invalid", error.Code);
        }

        var unchanged = await service.GetAsync(opening.Slug, Token);
        Assert.Equal(opening.Version, unchanged.Version);
        Assert.Empty(unchanged.Draft.Requirements);

        opening = await service.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Requirements =
                    [
                        new(data.Criterion, "principal", null, "", false) { RevisionOverride = 2 },
                    ],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        Assert.Equal("principal", Assert.Single(opening.Draft.Requirements).TargetLevelKey);
        Assert.Contains(Assert.Single(opening.Source.Criteria).Content.Levels, x =>
            x.Key == "principal"
        );
    }

    [Fact]
    public async Task OpeningTargets_RevisionOrTypeChangeWithUnchangedTarget_RetainsStaleTargetForReview()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await ReviseRubricAsync(scope, data.Criterion, "expert", "principal");
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await CreateAsync(scope, data.Type);
        opening = await SaveRequirementAsync(
            service,
            opening,
            new(data.Criterion, "expert", OpeningPriority.High, "Retained notes", false)
        );

        // Switching revisions keeps the human's target visible for review instead of erasing it.
        opening = await SaveRequirementAsync(
            service,
            opening,
            opening.Draft.Requirements[0] with
            {
                RevisionOverride = 2,
            }
        );
        Assert.Equal("expert", Assert.Single(opening.Draft.Requirements).TargetLevelKey);
        Assert.DoesNotContain(Assert.Single(opening.Source.Criteria).Content.Levels, x =>
            x.Key == "expert"
        );

        opening = await service.SaveDraftAsync(
            opening.Slug,
            new(opening.Draft with { OpeningType = null }, opening.Version, opening.SourceVersion),
            Token
        );
        Assert.Empty(opening.Source.Criteria);
        Assert.Equal("expert", Assert.Single(opening.Draft.Requirements).TargetLevelKey);
    }

    [Fact]
    public async Task OpeningScope_SavedRevisionOverride_ReviewsAndAppliesTargetAgainstEffectiveRubric()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            await ReviseRubricAsync(scope, data.Criterion, "expert", "principal");
            opening = await SaveRequirementAsync(
                scope.GetRequiredService<IOpeningsService>(),
                await CreateAsync(scope, data.Type),
                new(data.Criterion, "principal", OpeningPriority.High, "Override rubric", false)
                {
                    RevisionOverride = 2,
                }
            );
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(
                        opening.Version,
                        opening.SourceVersion,
                        "infer scope and cover AI Engineering"
                    ),
                    Token
                );
        }

        Assert.NotNull(conversation.Proposal!.Scope);
        Assert.Equal(
            "principal",
            conversation
                .Proposal.Requirements.Single(x => x.CriterionSlug == data.Criterion)
                .TargetLevelKey
        );
        var reviewed = conversation.ProposalSource!.Criteria.Single(x =>
            x.CriterionSlug == data.Criterion
        );
        Assert.True(reviewed.IsInherited);
        Assert.Equal(2, reviewed.Revision);
        Assert.Contains(reviewed.Content.Levels, x => x.Key == "principal");

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            opening = await scope
                .GetRequiredService<IOpeningConversations>()
                .ApplyProposalAsync(
                    opening.Slug,
                    conversation.Id,
                    new(opening.Version, conversation.Version),
                    Token
                );
        }

        var applied = opening.Draft.Requirements.Single(x => x.CriterionSlug == data.Criterion);
        Assert.Equal("principal", applied.TargetLevelKey);
        Assert.Equal(2, applied.RevisionOverride);
        Assert.Equal(
            2,
            opening.Source.Criteria.Single(x => x.CriterionSlug == data.Criterion).Revision
        );
    }

    [Fact]
    public async Task OpeningScope_TargetOnlyInTypeDefaultRubric_RejectsProposalWithoutChange()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await ReviseRubricAsync(scope, data.Criterion, "expert", "principal");
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await SaveRequirementAsync(
            service,
            await CreateAsync(scope, data.Type),
            new(data.Criterion, "expert", null, "", false)
        );
        // The retained target is stale under the selected override, so a proposal that keeps it
        // must not be reviewed against the type default rubric where it still exists.
        opening = await SaveRequirementAsync(
            service,
            opening,
            opening.Draft.Requirements[0] with
            {
                RevisionOverride = 2,
            }
        );

        await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
            scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(
                        opening.Version,
                        opening.SourceVersion,
                        "infer scope and cover AI Engineering"
                    ),
                    Token
                )
        );
        var retained = await service.GetAsync(opening.Slug, Token);
        Assert.Equal(opening.Version, retained.Version);
        Assert.Equal(2, Assert.Single(retained.Draft.Requirements).RevisionOverride);
        Assert.Empty(retained.Draft.AdditionalCriteria);
    }

    [Fact]
    public async Task OpeningScope_ReviewedOverrideRubricChanges_RejectsApplyWithoutChange()
    {
        var data = await PrepareAsync();
        OpeningDetail opening;
        OpeningConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            await ReviseRubricAsync(scope, data.Criterion, "expert", "principal");
            var service = scope.GetRequiredService<IOpeningsService>();
            opening = await SaveRequirementAsync(
                service,
                await CreateAsync(scope, data.Type),
                new(data.Criterion, "principal", null, "", false) { RevisionOverride = 2 }
            );
            // Unlinking detaches the requirement, so the current Opening source no longer
            // contains revision 2; only the proposal's own review snapshot does.
            opening = await service.SaveDraftAsync(
                opening.Slug,
                new(
                    opening.Draft with
                    {
                        OpeningType = null,
                    },
                    opening.Version,
                    opening.SourceVersion
                ),
                Token
            );
            conversation = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    opening.Slug,
                    new(
                        opening.Version,
                        opening.SourceVersion,
                        "infer scope and cover AI Engineering"
                    ),
                    Token
                );
            Assert.Equal(
                2,
                conversation
                    .ProposalSource!.Criteria.Single(x => x.CriterionSlug == data.Criterion)
                    .Revision
            );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var criteria = scope.GetRequiredService<ICriteriaService>();
            var criterion = await criteria.GetAsync(data.Criterion, Token);
            await criteria.SaveDraftAsync(
                data.Criterion,
                new(
                    criterion.Draft!.Content with
                    {
                        Levels = criterion
                            .Draft.Content.Levels.Select(x =>
                                x.Key == "principal" ? x with { Key = "distinguished" } : x
                            )
                            .ToArray(),
                    },
                    "",
                    criterion.Version
                ),
                Token
            );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            await Assert.ThrowsAsync<HiringConflictException>(() =>
                scope
                    .GetRequiredService<IOpeningConversations>()
                    .ApplyProposalAsync(
                        opening.Slug,
                        conversation.Id,
                        new(opening.Version, conversation.Version),
                        Token
                    )
            );
            var retained = await scope
                .GetRequiredService<IOpeningsService>()
                .GetAsync(opening.Slug, Token);
            Assert.Equal(opening.Version, retained.Version);
            Assert.Null(retained.Draft.OpeningType);
            Assert.Equal(
                1,
                (
                    await scope
                        .GetRequiredService<ICriteriaService>()
                        .ListAsync(new(0, 25), null, null, null, false, Token)
                ).TotalCount
            );
        }
    }

    /// <summary>Publishes the first rubric and drafts revision 2 with one level key replaced.</summary>
    private static async Task ReviseRubricAsync(
        IServiceProvider scope,
        string slug,
        string replacedKey,
        string newKey
    )
    {
        var criteria = scope.GetRequiredService<ICriteriaService>();
        var criterion = await criteria.GetAsync(slug, Token);
        criterion = await criteria.PublishAsync(slug, criterion.Version, Token);
        criterion = await criteria.ReviseAsync(slug, criterion.Version, Token);
        await criteria.SaveDraftAsync(
            slug,
            new(
                criterion.Draft!.Content with
                {
                    Levels = criterion
                        .Draft.Content.Levels.Select(x =>
                            x.Key == replacedKey
                                ? new RubricLevelDraft(
                                    newKey,
                                    "Principal",
                                    "Evidence for Principal"
                                )
                                : x
                        )
                        .ToArray(),
                },
                "",
                criterion.Version
            ),
            Token
        );
    }

    private static Task<OpeningDetail> SaveRequirementAsync(
        IOpeningsService service,
        OpeningDetail opening,
        OpeningRequirementDraft requirement
    ) =>
        service.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Requirements = [requirement],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );

    private async Task ChangeCriterionAsync(Guid owner, Guid organization, string slug)
    {
        await using var scope = fixture.Services(owner, organization);
        var service = scope.GetRequiredService<ICriteriaService>();
        var criterion = await service.GetAsync(slug, Token);
        await service.SaveDraftAsync(
            slug,
            new(
                criterion.Draft!.Content with
                {
                    Description = "Updated source",
                },
                criterion.Draft.Context,
                criterion.Version
            ),
            Token
        );
    }
}
