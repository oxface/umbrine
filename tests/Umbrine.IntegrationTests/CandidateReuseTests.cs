using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class CandidateReuseTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CandidateSources_ChangedSharedCv_PreservesCasesUntilExplicitRefresh()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var candidates = scope.GetRequiredService<ICandidatesService>();
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var briefs = scope.GetRequiredService<ICandidateBriefService>();
        var brief = await briefs.GetAsync(data.Case.Slug, Token);
        brief = await briefs.SaveAsync(
            data.Case.Slug,
            new(new("Prepared using the original CV.", []), brief.Version, brief.SourceVersion),
            Token
        );
        var candidate = await candidates.SaveSourcesAsync(
            data.Candidate.Slug,
            new(new("A newer shared CV.", "Reusable recruiter notes."), data.Candidate.Version),
            Token
        );
        var unchanged = await cases.GetAsync(data.Case.Slug, Token);
        Assert.True(unchanged.HasDifferentCandidateCv);
        Assert.Equal(data.Case.Context, unchanged.Context);
        Assert.False((await briefs.GetAsync(data.Case.Slug, Token)).IsSourceChanged);
        var secondOpening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
        var second = await cases.CreateAsync(
            new(candidate.Slug, secondOpening.Slug) { IncludeBackgroundNotes = true },
            Token
        );
        Assert.Equal(candidate.Sources.CvText, second.Context.CvText);
        Assert.Equal(candidate.Sources.BackgroundNotes, second.Context.BackgroundNotes);
        Assert.Equal("", second.Context.ScreeningNotes);
        var refreshed = await cases.RefreshCvAsync(
            data.Case.Slug,
            new(unchanged.Version, candidate.Version),
            Token
        );
        Assert.Equal(candidate.Sources.CvText, refreshed.Context.CvText);
        Assert.Equal(data.Case.Context.ScreeningNotes, refreshed.Context.ScreeningNotes);
        Assert.False(refreshed.HasDifferentCandidateCv);
        Assert.True((await briefs.GetAsync(data.Case.Slug, Token)).IsSourceChanged);
        var history = await cases.GetHistoryAsync(data.Case.Slug, new(), Token);
        Assert.Contains(history.Items, x => x.Action == "consideration.cv-refreshed");
        Assert.Contains(history.Items, x =>
            (x.Details?.GetRawText() ?? "").Contains(
                data.Case.Context.CvText,
                StringComparison.Ordinal
            )
        );
        Assert.DoesNotContain(
            "Ask for examples of failure testing.",
            System.Text.Json.JsonSerializer.Serialize(
                await candidates.GetHistoryAsync(candidate.Slug, new(), Token)
            )
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            cases.RefreshCvAsync(data.Case.Slug, new(unchanged.Version, candidate.Version), Token)
        );
    }

    [Fact]
    public async Task CandidateCvRefresh_ChangedProfileOrArchivedCase_RejectsStaleWrites()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var candidates = scope.GetRequiredService<ICandidatesService>();
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var candidate = await candidates.SaveSourcesAsync(
            data.Candidate.Slug,
            new(new("Updated CV", ""), data.Candidate.Version),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            cases.RefreshCvAsync(
                data.Case.Slug,
                new(data.Case.Version, data.Candidate.Version),
                Token
            )
        );
        var archived = await cases.SetArchivedAsync(
            data.Case.Slug,
            new(true, data.Case.Version),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            cases.RefreshCvAsync(data.Case.Slug, new(archived.Version, candidate.Version), Token)
        );
        Assert.Equal(data.Case.Context, (await cases.GetAsync(data.Case.Slug, Token)).Context);
    }

    [Fact]
    public async Task CandidateMatching_ExactScopedIdentifiers_ReturnsHintsWithoutMerging()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var service = scope.GetRequiredService<ICandidatesService>();
        var candidate = await service.SaveAsync(
            data.Candidate.Slug,
            new(
                data.Candidate.Profile with
                {
                    Email = " First_%@Example.test ",
                    ExternalSystem = "SmartRecruiters",
                    ExternalReference = "ATS_%42",
                },
                data.Candidate.Version
            ),
            Token
        );
        var emailMatch = Assert.Single(
            await service.FindMatchesAsync("first_%@example.test", null, null, Token)
        );
        Assert.Equal(candidate.Slug, emailMatch.Candidate.Slug);
        Assert.True(emailMatch.EmailMatches);
        Assert.False(emailMatch.ExternalIdentityMatches);
        var idMatch = Assert.Single(
            await service.FindMatchesAsync(null, "smartrecruiters", "ATS_%42", Token)
        );
        Assert.True(idMatch.ExternalIdentityMatches);
        Assert.Empty(
            await service.FindMatchesAsync(
                "firstABC@example.test",
                "different-system",
                "ATS_%42",
                Token
            )
        );
        Assert.Empty(await service.FindMatchesAsync(null, null, "ATS_%42", Token));
        Assert.Empty(await service.FindMatchesAsync(null, null, null, Token));
        var duplicate = await service.CreateAsync(Token);
        await service.SaveAsync(duplicate.Slug, new(candidate.Profile, duplicate.Version), Token);
        Assert.Equal(
            2,
            (await service.FindMatchesAsync(candidate.Profile.Email, null, null, Token)).Count
        );
        await service.SetArchivedAsync(candidate.Slug, new(true, candidate.Version), Token);
        Assert.Contains(
            await service.FindMatchesAsync(null, "SmartRecruiters", "ATS_%42", Token),
            x => x.Candidate.IsArchived
        );
        var other = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var foreign = fixture.Services(other.Owner, other.Organization);
        Assert.Empty(
            await foreign
                .GetRequiredService<ICandidatesService>()
                .FindMatchesAsync(candidate.Profile.Email, "SmartRecruiters", "ATS_%42", Token)
        );
    }

    [Fact]
    public async Task OpeningCandidateRegistration_ValidInput_CommitsProfileCaseSourcesAndAuditTogether()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var result = await cases.RegisterCandidateAsync(
            new(
                data.Opening.Slug,
                new("New person", "new@example.test", "42") { ExternalSystem = "ATS" },
                new("Shared CV", "General notes"),
                true
            ),
            Token
        );
        var candidates = scope.GetRequiredService<ICandidatesService>();
        var candidate = await candidates.GetAsync(result.Candidate.Slug, Token);
        Assert.Equal(data.Opening.Slug, result.Opening.Slug);
        Assert.Equal("Shared CV", candidate.Sources.CvText);
        Assert.Equal(candidate.Sources.CvText, result.Context.CvText);
        Assert.Equal("General notes", result.Context.BackgroundNotes);
        Assert.Equal("", result.Context.ScreeningNotes);
        Assert.Equal("ATS", candidate.Profile.ExternalSystem);
        Assert.Single((await candidates.GetHistoryAsync(candidate.Slug, new(), Token)).Items);
        Assert.Single((await cases.GetHistoryAsync(result.Slug, new(), Token)).Items);
    }

    [Fact]
    public async Task OpeningCandidateRegistration_InvalidOpeningOrMissingAuthority_CreatesNoOrphan()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var candidates = scope.GetRequiredService<ICandidatesService>();
        var before = (
            await candidates.ListAsync(new(), null, "all", null, false, Token)
        ).TotalCount;
        var cases = scope.GetRequiredService<IConsiderationsService>();
        await Assert.ThrowsAsync<OpeningNotFoundException>(() =>
            cases.RegisterCandidateAsync(
                new("missing-opening", new("No orphan", "", ""), new("", ""), false),
                Token
            )
        );
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(CandidatePermissions.Maintain, false, 1), Token);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            cases.RegisterCandidateAsync(
                new(data.Opening.Slug, new("No authority", "", ""), new("", ""), false),
                Token
            )
        );
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        // Viewing requires an explicit grant after removing maintenance.
        await fresh
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(CandidatePermissions.View, true, 0), Token);
        Assert.Equal(
            before,
            (
                await fresh
                    .GetRequiredService<ICandidatesService>()
                    .ListAsync(new(), null, "all", null, false, Token)
            ).TotalCount
        );
    }

    [Fact]
    public async Task CandidateSources_CaseMaintenanceWithoutCandidateMaintenance_DeniesSharedWrites()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(data.Owner, new(CandidatePermissions.View, true, 0), Token);
        await permissions.ChangeAsync(
            data.Owner,
            new(CandidatePermissions.Maintain, false, 1),
            Token
        );
        var candidates = scope.GetRequiredService<ICandidatesService>();
        Assert.Equal(
            data.Candidate.Sources,
            (await candidates.GetAsync(data.Candidate.Slug, Token)).Sources
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            candidates.SaveSourcesAsync(
                data.Candidate.Slug,
                new(new("Unauthorized CV", ""), data.Candidate.Version),
                Token
            )
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            scope
                .GetRequiredService<IHiringTextFormatting>()
                .FormatCandidateTextAsync(data.Candidate.Slug, new("Selected text"), Token)
        );
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var updated = await cases.SaveScreeningNotesAsync(
            data.Case.Slug,
            new("Authorized private screening.", data.Case.Version),
            Token
        );
        Assert.Equal("Authorized private screening.", updated.Context.ScreeningNotes);
        Assert.Equal(
            data.Candidate.Sources,
            (await candidates.GetAsync(data.Candidate.Slug, Token)).Sources
        );
    }

    [Fact]
    public async Task CandidateBackground_OptInRefreshAndRemoval_KeepsScreeningAndEvidenceSeparate()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var candidates = scope.GetRequiredService<ICandidatesService>();
        var briefs = scope.GetRequiredService<ICandidateBriefService>();
        var initial = await briefs.GetAsync(data.Case.Slug, Token);
        Assert.Equal("", initial.Context.BackgroundNotes);
        Assert.False(data.Case.UsesCandidateBackgroundNotes);
        var selected = await cases.SelectBackgroundAsync(
            data.Case.Slug,
            new(true, data.Case.Version, data.Candidate.Version),
            Token
        );
        Assert.Equal(data.Candidate.Sources.BackgroundNotes, selected.Context.BackgroundNotes);
        Assert.Equal(data.Case.Context.ScreeningNotes, selected.Context.ScreeningNotes);
        var brief = await briefs.GetAsync(data.Case.Slug, Token);
        brief = await briefs.SaveAsync(
            data.Case.Slug,
            new(new("Prepared with selected background.", []), brief.Version, brief.SourceVersion),
            Token
        );
        var changed = await candidates.SaveSourcesAsync(
            data.Candidate.Slug,
            new(
                data.Candidate.Sources with
                {
                    BackgroundNotes = "A newer reusable background claim.",
                },
                data.Candidate.Version
            ),
            Token
        );
        Assert.False((await briefs.GetAsync(data.Case.Slug, Token)).IsSourceChanged);
        await using var fresh = fixture.Services(data.Owner, data.Organization);
        var freshCases = fresh.GetRequiredService<IConsiderationsService>();
        var retained = await freshCases.GetAsync(data.Case.Slug, Token);
        Assert.Equal(data.Candidate.Sources.BackgroundNotes, retained.Context.BackgroundNotes);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            freshCases.SelectBackgroundAsync(
                data.Case.Slug,
                new(true, retained.Version, data.Candidate.Version),
                Token
            )
        );
        var refreshed = await freshCases.SelectBackgroundAsync(
            data.Case.Slug,
            new(true, retained.Version, changed.Version),
            Token
        );
        Assert.Equal(changed.Sources.BackgroundNotes, refreshed.Context.BackgroundNotes);
        Assert.True(
            (
                await fresh
                    .GetRequiredService<ICandidateBriefService>()
                    .GetAsync(data.Case.Slug, Token)
            ).IsSourceChanged
        );
        var removed = await freshCases.SelectBackgroundAsync(
            data.Case.Slug,
            new(false, refreshed.Version, changed.Version),
            Token
        );
        Assert.Equal("", removed.Context.BackgroundNotes);
        Assert.False(removed.UsesCandidateBackgroundNotes);
        Assert.Equal(data.Case.Context.ScreeningNotes, removed.Context.ScreeningNotes);
        var history = await freshCases.GetHistoryAsync(data.Case.Slug, new(), Token);
        Assert.Contains(history.Items, x => x.Action == "consideration.background-selected");
        Assert.Contains(history.Items, x => x.Action == "consideration.background-removed");
        Assert.Equal(
            changed.Sources,
            (
                await fresh.GetRequiredService<ICandidatesService>().GetAsync(changed.Slug, Token)
            ).Sources
        );
    }

    [Fact]
    public async Task CandidateBackground_RemovedDuringReview_RequiresRefinementAndDropsCitations()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await fixture.SetInferenceLimit(data.Organization.ToString("D"), 20, 1000000);
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var selected = await cases.SelectBackgroundAsync(
            data.Case.Slug,
            new(true, data.Case.Version, data.Candidate.Version),
            Token
        );
        var conversations = scope.GetRequiredService<ICandidateBriefConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.Case.Slug,
            new(selected.Version, "Use selected sources."),
            Token
        );
        Assert.Contains("candidate-background", conversation.Proposal!.Findings[0].SourceKeys);
        var removed = await cases.SelectBackgroundAsync(
            data.Case.Slug,
            new(false, selected.Version, data.Candidate.Version),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            conversations.ApplyProposalAsync(
                data.Case.Slug,
                conversation.Id,
                new(removed.Version, conversation.Version),
                Token
            )
        );
        conversation = await conversations.RefineProposalAsync(
            data.Case.Slug,
            conversation.Id,
            new(removed.Version, conversation.Version, "Use only current selected sources."),
            Token
        );
        Assert.DoesNotContain(
            "candidate-background",
            conversation.Proposal!.Findings[0].SourceKeys
        );
        var applied = await conversations.ApplyProposalAsync(
            data.Case.Slug,
            conversation.Id,
            new(removed.Version, conversation.Version),
            Token
        );
        Assert.Equal("", applied.Context.BackgroundNotes);
        Assert.Equal(data.Case.Context.ScreeningNotes, applied.Context.ScreeningNotes);
    }

    [Fact]
    public async Task CandidateBriefRefinement_RemovedBackground_StartsFreshWorkingHistory()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await fixture.SetInferenceLimit(data.Organization.ToString("D"), 20, 1000000);
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var selected = await cases.SelectBackgroundAsync(
            data.Case.Slug,
            new(true, data.Case.Version, data.Candidate.Version),
            Token
        );
        var background = data.Candidate.Sources.BackgroundNotes;
        const string firstInstruction = "Draft from the selected background.";
        var conversations = scope.GetRequiredService<ICandidateBriefConversations>();
        var conversation = await conversations.GenerateProposalAsync(
            data.Case.Slug,
            new(selected.Version, firstInstruction),
            Token
        );
        Assert.Contains(fixture.InferenceClients.Requests.Last(), message =>
            message.Text.Contains(background, StringComparison.Ordinal)
        );
        var removed = await cases.SelectBackgroundAsync(
            data.Case.Slug,
            new(false, selected.Version, data.Candidate.Version),
            Token
        );

        await using var fresh = fixture.Services(data.Owner, data.Organization);
        conversations = fresh.GetRequiredService<ICandidateBriefConversations>();
        const string restartInstruction = "Use only the current sources.";
        var before = fixture.InferenceClients.Calls;
        conversation = await conversations.RefineProposalAsync(
            data.Case.Slug,
            conversation.Id,
            new(removed.Version, conversation.Version, restartInstruction),
            Token
        );

        var restarted = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.StartsFreshTurn(restarted, background, firstInstruction);
        Assert.Null(ReadInput(restarted[^1]).PreviousProposal);
        // The visible transcript keeps every submitted instruction.
        Assert.Equal(2, conversation.Messages.Count(message => message.Role == "user"));
        Assert.Contains(conversation.Messages, message => message.Text == firstInstruction);

        // Unchanged sources keep the conversation's working history and latest proposal.
        before = fixture.InferenceClients.Calls;
        conversation = await conversations.RefineProposalAsync(
            data.Case.Slug,
            conversation.Id,
            new(removed.Version, conversation.Version, "Add a discussion reminder."),
            Token
        );

        var resumed = fixture.InferenceClients.Requests.Skip(before).ToArray();
        RefinementContextAssertions.ResumesTurn(resumed, restartInstruction);
        Assert.DoesNotContain(resumed[0], message =>
            message.Text.Contains(background, StringComparison.Ordinal)
        );
        Assert.NotNull(ReadInput(resumed[^1]).PreviousProposal);

        static CandidateBriefDraftInput ReadInput(ChatMessage[] request) =>
            JsonSerializer.Deserialize<CandidateBriefDraftInput>(
                request.Last(message => message.Role == ChatRole.User).Text,
                JsonSerializerOptions.Web
            )!;
    }
}
