using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Persistence;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class OpeningBlueprintTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<(Guid Owner, Guid Organization, OpeningDetail Opening)> PrepareAsync()
    {
        var data = await new InterviewContentTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(data.Owner, new(OpeningPermissions.Maintain, true, 0), Token);
        await permissions.ChangeAsync(data.Owner, new(OpeningTypePermissions.View, true, 0), Token);
        var service = scope.GetRequiredService<IOpeningsService>();
        var opening = await service.CreateAsync(Token);
        opening = await service.SaveDraftAsync(
            opening.Slug,
            new(
                opening.Draft with
                {
                    Name = "Engineer",
                    AdditionalCriteria = [new(data.Criterion.Slug, 1)],
                },
                opening.Version,
                opening.SourceVersion
            ),
            Token
        );
        return (data.Owner, data.Organization, opening);
    }

    [Fact]
    public async Task Blueprint_ManualDraft_RoundTripsWarningsHistoryAndIndependentOpeningVersion()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningBlueprintService>();
        var draft = await service.GetAsync(data.Opening.Slug, Token);
        Assert.Equal(0, draft.Version);
        Assert.Equal(
            0,
            await scope
                .GetRequiredService<HiringDbContext>()
                .Database.SqlQuery<long>(
                    $"SELECT COUNT(*) AS \"Value\" FROM hiring.opening_blueprints WHERE \"OrganizationId\" = {data.Organization}"
                )
                .SingleAsync(Token)
        );
        var content = new OpeningBlueprintContent(
            "My plan",
            "Manual",
            30,
            [
                new(
                    "technical",
                    "Technical",
                    "Discuss APIs",
                    "Technical interviewer",
                    45,
                    [data.Opening.Source.Criteria[0].CriterionSlug]
                ),
            ]
        );
        var saved = await service.SaveAsync(
            data.Opening.Slug,
            new(content, "Keep my context", 0, draft.SourceVersion),
            Token
        );
        Assert.Contains(saved.Analysis.Warnings, x => x.Code == "budget-exceeded");
        Assert.Equal(
            data.Opening.Version,
            (
                await scope
                    .GetRequiredService<IOpeningsService>()
                    .GetAsync(data.Opening.Slug, Token)
            ).Version
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        service = fresh.GetRequiredService<IOpeningBlueprintService>();
        var restored = await service.GetAsync(data.Opening.Slug, Token);
        Assert.Equal("Keep my context", restored.Context);
        Assert.Equal(45, restored.Content.Sections[0].Minutes);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)restored.Content.Sections[0].CriterionSlugs).Clear()
        );
        Assert.Single((await service.GetHistoryAsync(data.Opening.Slug, new(), Token)).Items);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            service.SaveAsync(data.Opening.Slug, new(content, "", 0, restored.SourceVersion), Token)
        );
    }

    [Fact]
    public async Task BlueprintConversation_RestartRefineApply_RetainsPrivateNativeHistoryAndExplicitAdoption()
    {
        var data = await PrepareAsync();
        OpeningBlueprintConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            conversation = await scope
                .GetRequiredService<IOpeningBlueprintConversations>()
                .GenerateProposalAsync(data.Opening.Slug, new(0, ""), Token);
            Assert.Equal(4, conversation.Proposal!.Sections.Count);
            Assert.Contains(
                "saved Opening",
                Assert.Single(conversation.Messages, x => x.Role == "user").Text
            );
            Assert.Equal(
                0,
                (
                    await scope
                        .GetRequiredService<IOpeningBlueprintService>()
                        .GetAsync(data.Opening.Slug, Token)
                ).Version
            );
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var conversations = fresh.GetRequiredService<IOpeningBlueprintConversations>();
        conversation = await conversations.RefineProposalAsync(
            data.Opening.Slug,
            conversation.Id,
            new(0, conversation.Version, "Preserve all sections and improve the plan description."),
            Token
        );
        Assert.Equal(2, conversation.Messages.Count(x => x.Role == "user"));
        var calls = fixture.InferenceClients.Calls;
        var result = await conversations.ApplyProposalAsync(
            data.Opening.Slug,
            conversation.Id,
            new(0, conversation.Version),
            Token
        );
        Assert.Equal(calls, fixture.InferenceClients.Calls);
        Assert.Equal(1, result.Version);
        Assert.Equal(60, result.Content.TotalMinutes);
        Assert.Empty(result.Analysis.Warnings);
        Assert.Equal(
            "applied",
            (await conversations.GetLatestConversationAsync(data.Opening.Slug, Token))!.Status
        );
        Assert.Equal(
            "opening.blueprint-proposal-applied",
            Assert
                .Single(
                    (
                        await fresh
                            .GetRequiredService<IOpeningBlueprintService>()
                            .GetHistoryAsync(data.Opening.Slug, new(), Token)
                    ).Items
                )
                .Action
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unit_ManualBlueprintEditDuringGeneration_CompletesBeforeInferenceAndPreventsStaleAdoption(
        bool blueprint
    )
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.InferenceClients.BeforeResponse = async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
        };
        async Task<(Guid Id, long Version, bool IsStale)> GenerateAsync()
        {
            if (blueprint)
            {
                var result = await scope
                    .GetRequiredService<IOpeningBlueprintConversations>()
                    .GenerateProposalAsync(data.Opening.Slug, new(0, "Draft the plan."), Token);
                return (result.Id, result.Version, result.IsStale);
            }

            var opening = await scope
                .GetRequiredService<IOpeningConversations>()
                .GenerateProposalAsync(
                    data.Opening.Slug,
                    new(data.Opening.Version, data.Opening.SourceVersion, "Clarify the Opening."),
                    Token
                );
            return (opening.Id, opening.Version, opening.IsStale);
        }

        var generating = GenerateAsync();
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token);
            await using var human = fixture.Services(data.Owner, data.Organization);
            var service = human.GetRequiredService<IOpeningBlueprintService>();
            var draft = await service.GetAsync(data.Opening.Slug, Token);
            using var editing = CancellationTokenSource.CreateLinkedTokenSource(Token);
            editing.CancelAfter(TimeSpan.FromSeconds(10));
            var saved = await service.SaveAsync(
                data.Opening.Slug,
                new(new("Human plan", "", null, []), "Human context", 0, draft.SourceVersion),
                editing.Token
            );
            var changedOpening = data.Opening;
            if (!blueprint)
                changedOpening = await human
                    .GetRequiredService<IOpeningsService>()
                    .SaveDraftAsync(
                        data.Opening.Slug,
                        new(
                            data.Opening.Draft with
                            {
                                Description = "Human Opening edit",
                            },
                            data.Opening.Version,
                            data.Opening.SourceVersion
                        ),
                        editing.Token
                    );
            Assert.False(generating.IsCompleted);
            release.TrySetResult();
            var proposal = await generating;
            Assert.True(proposal.IsStale);
            await using var adoption = fixture.Services(data.Owner, data.Organization);
            if (blueprint)
                await Assert.ThrowsAsync<HiringConflictException>(() =>
                    adoption
                        .GetRequiredService<IOpeningBlueprintConversations>()
                        .ApplyProposalAsync(
                            data.Opening.Slug,
                            proposal.Id,
                            new(saved.Version, proposal.Version),
                            Token
                        )
                );
            else
                await Assert.ThrowsAsync<HiringConflictException>(() =>
                    adoption
                        .GetRequiredService<IOpeningConversations>()
                        .ApplyProposalAsync(
                            data.Opening.Slug,
                            proposal.Id,
                            new(changedOpening.Version, proposal.Version),
                            Token
                        )
                );
            Assert.Equal(
                "Human plan",
                (await service.GetAsync(data.Opening.Slug, Token)).Content.Name
            );
        }
        finally
        {
            release.TrySetResult();
            fixture.InferenceClients.BeforeResponse = null;
            await generating;
        }
    }

    [Fact]
    public async Task BlueprintConversation_ChangedOpeningOrManualDraft_RefusesStaleAdoption()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversations = scope.GetRequiredService<IOpeningBlueprintConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.Opening.Slug,
            new(0, "Draft interview structure."),
            Token
        );
        var openings = scope.GetRequiredService<IOpeningsService>();
        await openings.SaveDraftAsync(
            data.Opening.Slug,
            new(
                data.Opening.Draft with
                {
                    Description = "New project requirements",
                },
                data.Opening.Version,
                data.Opening.SourceVersion
            ),
            Token
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        conversations = fresh.GetRequiredService<IOpeningBlueprintConversations>();
        Assert.True(
            (await conversations.GetLatestConversationAsync(data.Opening.Slug, Token))!.IsStale
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                data.Opening.Slug,
                conversation.Id,
                new(0, conversation.Version),
                Token
            )
        );
        conversation = await conversations.RefineProposalAsync(
            data.Opening.Slug,
            conversation.Id,
            new(0, conversation.Version, "Use the new requirements."),
            Token
        );
        var service = fresh.GetRequiredService<IOpeningBlueprintService>();
        var draft = await service.GetAsync(data.Opening.Slug, Token);
        await service.SaveAsync(
            data.Opening.Slug,
            new(new("Manual", "", null, []), "Manual context", 0, draft.SourceVersion),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                data.Opening.Slug,
                conversation.Id,
                new(1, conversation.Version),
                Token
            )
        );
    }

    [Fact]
    public async Task Blueprint_SourceChanged_PreservesExistingSectionsForExplicitRepair()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningBlueprintService>();
        var original = await service.GetAsync(data.Opening.Slug, Token);
        var slug = data.Opening.Source.Criteria[0].CriterionSlug;
        var content = new OpeningBlueprintContent(
            "Plan",
            "",
            60,
            [new("technical", "Technical", "APIs", "Technical", 60, [slug])]
        );
        await service.SaveAsync(
            data.Opening.Slug,
            new(content, "", 0, original.SourceVersion),
            Token
        );
        await scope
            .GetRequiredService<IOpeningsService>()
            .SaveDraftAsync(
                data.Opening.Slug,
                new(
                    data.Opening.Draft with
                    {
                        Requirements = [new(slug, null, null, "", true)],
                    },
                    data.Opening.Version,
                    data.Opening.SourceVersion
                ),
                Token
            );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        service = fresh.GetRequiredService<IOpeningBlueprintService>();
        var changed = await service.GetAsync(data.Opening.Slug, Token);
        Assert.True(changed.IsSourceChanged);
        Assert.Contains(changed.Analysis.Warnings, x => x.Code == "criterion-unavailable");
        await service.SaveAsync(
            data.Opening.Slug,
            new(changed.Content, "Reviewing", changed.Version, changed.SourceVersion),
            Token
        );
        Assert.False((await service.GetAsync(data.Opening.Slug, Token)).IsSourceChanged);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BlueprintConversation_ProviderFailure_RetainsPreviousNativeHeadAndVisibleFailure(
        bool refinement
    )
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<IOpeningBlueprintConversations>();
        var previous = refinement
            ? await service.GenerateProposalAsync(
                data.Opening.Slug,
                new(0, "Draft a structure."),
                Token
            )
            : null;
        fixture.InferenceClients.BeforeResponse = _ =>
            throw new AuthoringUnavailableException("inference.failed");
        try
        {
            await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                previous is null
                    ? service.GenerateProposalAsync(
                        data.Opening.Slug,
                        new(0, "Draft a structure."),
                        Token
                    )
                    : service.RefineProposalAsync(
                        data.Opening.Slug,
                        previous.Id,
                        new(0, previous.Version, "Refine the structure."),
                        Token
                    )
            );
        }
        finally
        {
            fixture.InferenceClients.BeforeResponse = null;
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var restored = await fresh
            .GetRequiredService<IOpeningBlueprintConversations>()
            .GetLatestConversationAsync(data.Opening.Slug, Token);
        Assert.NotNull(restored);
        Assert.Equal(refinement ? "review" : "failed", restored.Status);
        Assert.Contains(restored.Messages, message =>
            message.Role == "activity" && message.Text == "failed"
        );
        Assert.Equal(
            0,
            (
                await fresh
                    .GetRequiredService<IOpeningBlueprintService>()
                    .GetAsync(data.Opening.Slug, Token)
            ).Version
        );
        if (previous is not null)
        {
            var resumed = await fresh
                .GetRequiredService<IOpeningBlueprintConversations>()
                .RefineProposalAsync(
                    data.Opening.Slug,
                    restored.Id,
                    new(0, restored.Version, "Retry refinement."),
                    Token
                );
            Assert.NotNull(resumed.Proposal);
            Assert.Equal(previous.Proposal!.Name, resumed.Proposal.Name);
        }
    }

    [Fact]
    public async Task BlueprintRefinement_UnlinkedRubricAfterViewRevoked_StartsFreshWorkingHistory()
    {
        var data = await PrepareAsync();
        const string rubric = "Observable ";
        const string firstInstruction = "Draft from the linked rubric.";
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var conversation = await scope
                .GetRequiredService<IOpeningBlueprintConversations>()
                .GenerateProposalAsync(data.Opening.Slug, new(0, firstInstruction), Token);
            Assert.Contains(fixture.InferenceClients.Requests.Last(), message =>
                message.Text.Contains(rubric, StringComparison.Ordinal)
            );
            Assert.NotNull(conversation.Proposal);
            await scope
                .GetRequiredService<IOpeningsService>()
                .SaveDraftAsync(
                    data.Opening.Slug,
                    new(
                        data.Opening.Draft with
                        {
                            AdditionalCriteria = [],
                        },
                        data.Opening.Version,
                        data.Opening.SourceVersion
                    ),
                    Token
                );
            await scope
                .GetRequiredService<IBusinessPermissions>()
                .ChangeAsync(data.Owner, new(HiringPermissions.Maintain, false, 1), Token);
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var criterionSlug = data.Opening.Source.Criteria[0].CriterionSlug;
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            fresh.GetRequiredService<ICriteriaService>().GetAsync(criterionSlug, Token)
        );
        var conversations = fresh.GetRequiredService<IOpeningBlueprintConversations>();
        var retained = (await conversations.GetLatestConversationAsync(data.Opening.Slug, Token))!;
        const string restartInstruction = "Plan only from the current Opening.";
        var before = fixture.InferenceClients.Calls;
        // Inspect what reached the provider first; reused stale context would also fail validation.
        var failure = await Record.ExceptionAsync(() =>
            conversations.RefineProposalAsync(
                data.Opening.Slug,
                retained.Id,
                new(0, retained.Version, restartInstruction),
                Token
            )
        );

        var restarted = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.StartsFreshTurn(restarted, rubric, firstInstruction);
        Assert.Null(ReadInput(restarted[^1]).PreviousProposal);
        Assert.Null(failure);
        var refined = (await conversations.GetLatestConversationAsync(data.Opening.Slug, Token))!;
        Assert.Contains(refined.Messages, message => message.Text == firstInstruction);

        // Unchanged sources keep the conversation's working history and latest proposal.
        before = fixture.InferenceClients.Calls;
        await conversations.RefineProposalAsync(
            data.Opening.Slug,
            refined.Id,
            new(0, refined.Version, "Shorten the introduction."),
            Token
        );

        var resumed = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.DoesNotContain(resumed[0], message =>
            message.Text.Contains(rubric, StringComparison.Ordinal)
        );
        Assert.NotNull(ReadInput(resumed[^1]).PreviousProposal);

        static OpeningBlueprintDraftInput ReadInput(ChatMessage[] request) =>
            JsonSerializer.Deserialize<OpeningBlueprintDraftInput>(
                request.Last(message => message.Role == ChatRole.User).Text,
                JsonSerializerOptions.Web
            )!;
    }

    [Fact]
    public async Task Blueprint_AuthorityAndTenantIsolation_DeniesUnrelatedUsersAndPrivateConversations()
    {
        var data = await PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversation = await scope
            .GetRequiredService<IOpeningBlueprintConversations>()
            .GenerateProposalAsync(data.Opening.Slug, new(0, "Draft structure."), Token);
        var other = (await fixture.Account("blueprint-other-" + Guid.NewGuid())).Id;
        await using var outsider = fixture.Services(other, data.Organization);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            outsider
                .GetRequiredService<IOpeningBlueprintService>()
                .GetAsync(data.Opening.Slug, Token)
        );
        await scope
            .GetRequiredService<HiringDbContext>()
            .Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO access.memberships (\"OrganizationId\", \"UserId\", \"IsActive\", \"CanAdminister\", \"CanManageBusinessGrants\", \"Version\", \"AdmittedAt\") VALUES ({data.Organization}, {other}, true, false, false, 1, now())",
                Token
            );
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(other, new(OpeningPermissions.Maintain, true, 0), Token);
        await permissions.ChangeAsync(other, new(HiringPermissions.View, true, 0), Token);
        await permissions.ChangeAsync(other, new(OpeningTypePermissions.View, true, 0), Token);
        await using (var maintainer = fixture.Services(other, data.Organization))
        {
            var privateConversations =
                maintainer.GetRequiredService<IOpeningBlueprintConversations>();
            Assert.Null(
                await privateConversations.GetLatestConversationAsync(data.Opening.Slug, Token)
            );
            await Assert.ThrowsAsync<OpeningNotFoundException>(() =>
                privateConversations.ApplyProposalAsync(
                    data.Opening.Slug,
                    conversation.Id,
                    new(0, conversation.Version),
                    Token
                )
            );
        }

        var foreign = await PrepareAsync();
        await using var tenant = fixture.Services(foreign.Owner, foreign.Organization);
        await Assert.ThrowsAsync<OpeningNotFoundException>(() =>
            tenant.GetRequiredService<IOpeningBlueprintService>().GetAsync(data.Opening.Slug, Token)
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(OpeningPermissions.Maintain, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            scope
                .GetRequiredService<IOpeningBlueprintConversations>()
                .ApplyProposalAsync(
                    data.Opening.Slug,
                    conversation.Id,
                    new(0, conversation.Version),
                    Token
                )
        );
    }
}
