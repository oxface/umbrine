using System.Text.Json;
using Gloaming.Conversations.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Persistence;
using Umbrine.Inference.Allowance;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class InterviewPreparationConversationTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PreparationConversation_RestartRefineAndApply_RetainsNativeStateAndOnlyChangesGuide()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        InterviewPreparationConversation conversation;
        long caseVersion;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            caseVersion = (
                await scope
                    .GetRequiredService<IConsiderationsService>()
                    .GetAsync(data.CaseSlug, Token)
            ).Version;
            conversation = await scope
                .GetRequiredService<IInterviewPreparationConversations>()
                .GenerateProposalAsync(data.CaseSlug, new(0, "", [data.PersonId]), Token);
            Assert.Equal("review", conversation.Status);
            Assert.Equal(
                data.Item.Slug,
                Assert.Single(conversation.Proposal!.Sections[1].Materials).Slug
            );
            Assert.Equal(9, conversation.Analysis[1].SelectedKnownMinutes);
            Assert.Contains("available-shortfall", conversation.Analysis[1].WarningCodes);
            Assert.Equal(
                0,
                (
                    await scope
                        .GetRequiredService<IInterviewPreparationService>()
                        .GetAsync(data.CaseSlug, Token)
                ).Version
            );
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var conversations = scope.GetRequiredService<IInterviewPreparationConversations>();
            var retained = await conversations.GetLatestConversationAsync(data.CaseSlug, Token);
            Assert.Equal(conversation.Id, retained!.Id);
            Assert.Equal([data.PersonId], retained.ParticipantIds);
            conversation = await conversations.RefineProposalAsync(
                data.CaseSlug,
                conversation.Id,
                new(0, conversation.Version, "Keep time for discussing failures.", [data.PersonId]),
                Token
            );
            Assert.Equal(2, conversation.Messages.Count(x => x.Proposal is not null));
            Assert.False(conversation.IsStale);
        }

        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var saved = await scope
                .GetRequiredService<IInterviewPreparationConversations>()
                .ApplyProposalAsync(
                    data.CaseSlug,
                    conversation.Id,
                    new(0, conversation.Version),
                    Token
                );
            Assert.Equal(1, saved.Version);
            Assert.NotEmpty(saved.Sections[1].Selection.DeliveryNotes);
            Assert.NotEmpty(saved.Sections[1].Selection.Materials[0].Rationale);
            Assert.Equal(
                caseVersion,
                (
                    await scope
                        .GetRequiredService<IConsiderationsService>()
                        .GetAsync(data.CaseSlug, Token)
                ).Version
            );
            var item = await scope
                .GetRequiredService<IInterviewContentService>()
                .GetAsync(data.Item.Slug, Token);
            Assert.Equal(data.Item.Version, item.Version);
            Assert.Equal(
                "applied",
                (
                    await scope
                        .GetRequiredService<IInterviewPreparationConversations>()
                        .GetLatestConversationAsync(data.CaseSlug, Token)
                )!.Status
            );
            Assert.Contains(
                (
                    await scope
                        .GetRequiredService<IConsiderationsService>()
                        .GetHistoryAsync(data.CaseSlug, new(), Token)
                ).Items,
                x => x.Action == "consideration.interview-prepared"
            );
        }
    }

    [Fact]
    public async Task PreparationConversation_SourceChanges_RejectsApplyUntilRefinedAgainstCurrentSources()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var conversations = scope.GetRequiredService<IInterviewPreparationConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.CaseSlug,
            new(0, "", []),
            Token
        );
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var record = await cases.GetAsync(data.CaseSlug, Token);
        await cases.SaveScreeningNotesAsync(
            data.CaseSlug,
            new("New source evidence", record.Version),
            Token
        );
        Assert.True(
            (await conversations.GetLatestConversationAsync(data.CaseSlug, Token))!.IsStale
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                data.CaseSlug,
                conversation.Id,
                new(0, conversation.Version),
                Token
            )
        );
        conversation = await conversations.RefineProposalAsync(
            data.CaseSlug,
            conversation.Id,
            new(0, conversation.Version, "Use updated screening.", []),
            Token
        );
        Assert.False(conversation.IsStale);
        await conversations.ApplyProposalAsync(
            data.CaseSlug,
            conversation.Id,
            new(0, conversation.Version),
            Token
        );
    }

    [Fact]
    public async Task PreparationRefinement_RemovedBackground_StartsFreshWorkingHistory()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var record = await cases.GetAsync(data.CaseSlug, Token);
        var selected = await cases.SelectBackgroundAsync(
            data.CaseSlug,
            new(true, record.Version, record.CandidateVersion),
            Token
        );
        var background = selected.Context.BackgroundNotes;
        Assert.NotEmpty(background);
        const string firstInstruction = "Prepare from the selected background.";
        var conversations = scope.GetRequiredService<IInterviewPreparationConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.CaseSlug,
            new(0, firstInstruction, [data.PersonId]),
            Token
        );
        Assert.Contains(fixture.InferenceClients.Requests.Last(), message =>
            message.Text.Contains(background, StringComparison.Ordinal)
        );
        await cases.SelectBackgroundAsync(
            data.CaseSlug,
            new(false, selected.Version, selected.CandidateVersion),
            Token
        );

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        conversations = fresh.GetRequiredService<IInterviewPreparationConversations>();
        const string restartInstruction = "Prepare from the current case only.";
        var before = fixture.InferenceClients.Calls;
        conversation = await conversations.RefineProposalAsync(
            data.CaseSlug,
            conversation.Id,
            new(0, conversation.Version, restartInstruction, [data.PersonId]),
            Token
        );

        var restarted = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.StartsFreshTurn(restarted, background, firstInstruction);
        Assert.Null(ReadInput(restarted[0]).PreviousProposal);
        Assert.Contains(conversation.Messages, message => message.Text == firstInstruction);

        // Unchanged sources keep the conversation's working history and latest proposal.
        before = fixture.InferenceClients.Calls;
        await conversations.RefineProposalAsync(
            data.CaseSlug,
            conversation.Id,
            new(0, conversation.Version, "Keep time for discussing failures.", [data.PersonId]),
            Token
        );

        var resumed = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.DoesNotContain(resumed[0], message =>
            message.Text.Contains(background, StringComparison.Ordinal)
        );
        Assert.NotNull(ReadInput(resumed[0]).PreviousProposal);

        static InterviewPreparationDraftInput ReadInput(ChatMessage[] request) =>
            JsonSerializer.Deserialize<InterviewPreparationDraftInput>(
                request.Last(message => message.Role == ChatRole.User).Text,
                JsonSerializerOptions.Web
            )!;
    }

    [Fact]
    public async Task PreparationConversation_ExcludedLibraryMaterial_ReportsGapWithoutDisclosureOrCreatingContent()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await scope
            .GetRequiredService<IInterviewContentExclusions>()
            .ExcludeAsync(
                data.Item.Slug,
                new(data.Item.Version, "Never expose my private reason"),
                Token
            );
        var conversations = scope.GetRequiredService<IInterviewPreparationConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.CaseSlug,
            new(0, "", [data.PersonId]),
            Token
        );
        Assert.Empty(conversation.Proposal!.Sections[1].Materials);
        Assert.Contains("available-shortfall", conversation.Analysis[1].WarningCodes);
        Assert.DoesNotContain(
            "Never expose",
            JsonSerializer.Serialize(conversation),
            StringComparison.Ordinal
        );
        await conversations.DiscardProposalAsync(
            data.CaseSlug,
            conversation.Id,
            new(conversation.Version),
            Token
        );
        Assert.Equal(
            0,
            (
                await scope
                    .GetRequiredService<IInterviewPreparationService>()
                    .GetAsync(data.CaseSlug, Token)
            ).Version
        );
        Assert.Equal(
            data.Item.Version,
            (
                await scope
                    .GetRequiredService<IInterviewContentService>()
                    .GetAsync(data.Item.Slug, Token)
            ).Version
        );
    }

    [Fact]
    public async Task PreparationConversation_FailedRefinement_RetainsPreviousProposalAndCanResume()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        InterviewPreparationConversation conversation;
        await using (var scope = fixture.Services(data.Owner, data.Organization))
        {
            var service = scope.GetRequiredService<IInterviewPreparationConversations>();
            conversation = await service.GenerateProposalAsync(
                data.CaseSlug,
                new(0, "", []),
                Token
            );
            var previousProposal = JsonSerializer.Serialize(conversation.Proposal);
            fixture.InferenceClients.BeforeResponse = _ =>
                throw new InvalidOperationException("Injected model failure");
            try
            {
                await Assert.ThrowsAsync<AuthoringUnavailableException>(() =>
                    service.RefineProposalAsync(
                        data.CaseSlug,
                        conversation.Id,
                        new(0, conversation.Version, "Try refining", []),
                        Token
                    )
                );
            }
            finally
            {
                fixture.InferenceClients.BeforeResponse = null;
            }

            var retained = await service.GetLatestConversationAsync(data.CaseSlug, Token);
            Assert.Equal(previousProposal, JsonSerializer.Serialize(retained!.Proposal));
            Assert.Equal("review", retained.Status);
            Assert.Contains(retained.Messages, x => x.Text == "failed");
            conversation = retained;
        }

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var conversations = fresh.GetRequiredService<IInterviewPreparationConversations>();
        conversation = await conversations.RefineProposalAsync(
            data.CaseSlug,
            conversation.Id,
            new(0, conversation.Version, "Retry with retained context", []),
            Token
        );
        await conversations.ApplyProposalAsync(
            data.CaseSlug,
            conversation.Id,
            new(0, conversation.Version),
            Token
        );
    }

    [Fact]
    public async Task PreparationConversation_RepeatedDeniedInitialAttempts_KeepsOneFailedConversationPerOwnerAndCase()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        var limitScope = data.Organization.ToString("D");
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var db = scope.GetRequiredService<HiringDbContext>();
        var service = scope.GetRequiredService<IInterviewPreparationConversations>();

        await fixture.SetInferenceLimit(limitScope, 1000, 100000000);
        var successful = await service.GenerateProposalAsync(
            data.CaseSlug,
            new(0, "Kept preparation", [data.PersonId]),
            Token
        );
        Assert.Equal("review", successful.Status);

        await fixture.SetInferenceLimit(limitScope, 0, 0);
        try
        {
            await DenyAsync("First denied attempt");
            await DenyAsync("Second denied attempt");
        }
        finally
        {
            await fixture.SetInferenceLimit(limitScope, 1000, 100000000);
        }

        var rows = (
            await db
                .Database.SqlQuery<string>(
                    $"""SELECT "Id"::text || '|' || "Status" AS "Value" FROM hiring.interview_preparation_conversations WHERE "OrganizationId" = {data.Organization} AND "OwnerId" = {data.Owner}"""
                )
                .ToListAsync(Token)
        )
            .Select(row => row.Split('|'))
            .Select(x => (Id: Guid.Parse(x[0]), Status: x[1]))
            .ToList();
        var failed = Assert.Single(rows, x => x.Status == "failed");
        Assert.Single(rows, x => x.Status == "discarded");
        Assert.Equal("review", Assert.Single(rows, x => x.Id == successful.Id).Status);
        Assert.Equal(3, rows.Count);

        var transcript = await new EfConversationTranscript<HiringDbContext>(
            db,
            data.Organization.ToString("D"),
            failed.Id.ToString("D")
        ).ReadAsync(cancellationToken: Token);
        Assert.Contains(transcript, x =>
            x.Payload.Contains("Second denied attempt", StringComparison.Ordinal)
        );
        Assert.DoesNotContain(transcript, x =>
            x.Payload.Contains("First denied attempt", StringComparison.Ordinal)
        );

        async Task DenyAsync(string instruction) =>
            await Assert.ThrowsAsync<InferenceAllowanceException>(() =>
                service.GenerateProposalAsync(
                    data.CaseSlug,
                    new(0, instruction, [data.PersonId]),
                    Token
                )
            );
    }

    [Fact]
    public async Task PreparationConversation_ForeignCaseOrUnknownParticipant_RejectsBeforeInference()
    {
        var data = await new InterviewPreparationTests(fixture).PrepareAsync();
        var other = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var outsider = fixture.Services(other.Owner, other.Organization);
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            outsider
                .GetRequiredService<IInterviewPreparationConversations>()
                .GenerateProposalAsync(data.CaseSlug, new(0, "", []), Token)
        );
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            scope
                .GetRequiredService<IInterviewPreparationConversations>()
                .GenerateProposalAsync(data.CaseSlug, new(0, "", [Guid.NewGuid()]), Token)
        );
        Assert.Null(
            await scope
                .GetRequiredService<IInterviewPreparationConversations>()
                .GetLatestConversationAsync(data.CaseSlug, Token)
        );
    }
}
