using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Considerations.Screening;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.IntegrationTests;

[Collection("Foundation")]
public sealed class ScreeningDecisionTests(FoundationFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static RecordScreeningDecision Request(
        ScreeningReview review,
        ScreeningOutcome outcome,
        string reason = ""
    ) => new(outcome, reason, review.Version, review.BasisVersion);

    [Fact]
    public async Task ScreeningDecision_Reconsideration_PersistsCaseOutcomeAndImmutableEvidenceWithoutChangingOtherCases()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        await scope
            .GetRequiredService<IBusinessPermissions>()
            .ChangeAsync(data.Owner, new(ConsiderationPermissions.Decide, true, 0), Token);
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var anotherOpening = await scope.GetRequiredService<IOpeningsService>().CreateAsync(Token);
        var other = await cases.CreateAsync(new(data.Candidate.Slug, anotherOpening.Slug), Token);
        var briefs = scope.GetRequiredService<ICandidateBriefService>();
        var brief = await briefs.GetAsync(data.Case.Slug, Token);
        brief = await briefs.SaveAsync(
            data.Case.Slug,
            new(new("Review evidence before interview", []), brief.Version, brief.SourceVersion),
            Token
        );
        var decisions = scope.GetRequiredService<IScreeningDecisions>();
        var basis = await decisions.GetAsync(data.Case.Slug, Token);
        Assert.Null(basis.Decision);
        Assert.True(basis.HasSavedBrief);
        var rejected = await decisions.RecordAsync(
            data.Case.Slug,
            Request(basis, ScreeningOutcome.Reject, "Insufficient evidence for this Opening"),
            Token
        );
        Assert.False(rejected.IsBasisChanged);
        Assert.Equal(ScreeningOutcome.Reject, rejected.Decision!.Outcome);
        Assert.Equal(data.Owner, rejected.Decision.DecidedBy);
        Assert.Equal(basis.Version + 1, rejected.Version);
        Assert.Equal(
            data.Candidate.Version,
            (
                await scope
                    .GetRequiredService<ICandidatesService>()
                    .GetAsync(data.Candidate.Slug, Token)
            ).Version
        );
        Assert.Null((await cases.GetAsync(other.Slug, Token)).ScreeningOutcome);
        var history = await cases.GetHistoryAsync(data.Case.Slug, new(), Token);
        var evidence = Assert.NotNull(
            Assert.Single(history.Items, x => x.Action == "consideration.screening-decided").Details
        );
        Assert.Equal(
            brief.Content.Summary,
            evidence.GetProperty("Brief").GetProperty("Summary").GetString()
        );
        Assert.Equal(
            data.Case.Context.CvText,
            evidence.GetProperty("Sources").GetProperty("CvText").GetString()
        );
        Assert.Equal(
            data.Case.Context.ScreeningNotes,
            evidence.GetProperty("Sources").GetProperty("ScreeningNotes").GetString()
        );
        await Assert.ThrowsAsync<HiringValidationException>(() =>
            decisions.RecordAsync(
                data.Case.Slug,
                Request(rejected, ScreeningOutcome.ProceedToInterview),
                Token
            )
        );
        var changedBrief = await briefs.GetAsync(data.Case.Slug, Token);
        await briefs.SaveAsync(
            data.Case.Slug,
            new(new("New evidence", []), changedBrief.Version, changedBrief.SourceVersion),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            decisions.RecordAsync(
                data.Case.Slug,
                Request(rejected, ScreeningOutcome.ProceedToInterview, "Reviewed"),
                Token
            )
        );
        var changed = await decisions.GetAsync(data.Case.Slug, Token);
        Assert.True(changed.IsBasisChanged);
        Assert.Equal(ScreeningOutcome.Reject, changed.Decision!.Outcome);
        Assert.Equal(
            brief.Content.Summary,
            evidence.GetProperty("Brief").GetProperty("Summary").GetString()
        );
        var accepted = await decisions.RecordAsync(
            data.Case.Slug,
            Request(changed, ScreeningOutcome.ProceedToInterview, "Reviewed new evidence"),
            Token
        );
        Assert.False(accepted.IsBasisChanged);
        Assert.Equal(ScreeningOutcome.ProceedToInterview, accepted.Decision!.Outcome);
        await using var read = fixture.Services(data.Owner, data.Organization);
        var restored = await read.GetRequiredService<IScreeningDecisions>()
            .GetAsync(data.Case.Slug, Token);
        Assert.InRange(
            (accepted.Decision.DecidedAt - restored.Decision!.DecidedAt).Duration().Ticks,
            0,
            9
        );
        Assert.Equal(
            accepted with
            {
                Decision = accepted.Decision with { DecidedAt = restored.Decision.DecidedAt },
            },
            restored
        );
        var rows = await read.GetRequiredService<IConsiderationsService>()
            .ListAsync(new(), null, data.Candidate.Slug, null, null, null, false, Token);
        Assert.Equal(
            ScreeningOutcome.ProceedToInterview,
            rows.Items.Single(x => x.Slug == data.Case.Slug).ScreeningOutcome
        );
        var candidates = scope.GetRequiredService<ICandidatesService>();
        var profile = await candidates.GetAsync(data.Candidate.Slug, Token);
        await candidates.SaveAsync(
            profile.Slug,
            new(profile.Profile with { Name = "Updated candidate identity" }, profile.Version),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            decisions.RecordAsync(
                data.Case.Slug,
                Request(accepted, ScreeningOutcome.Reject, "A decision against old sources"),
                Token
            )
        );
        var changedSources = await decisions.GetAsync(data.Case.Slug, Token);
        Assert.Equal(accepted.Version, changedSources.Version);
        Assert.True(changedSources.IsBasisChanged);
        Assert.True(changedSources.IsBriefStale);
        Assert.Equal(ScreeningOutcome.ProceedToInterview, changedSources.Decision!.Outcome);
        Assert.Equal(
            2,
            (await cases.GetHistoryAsync(data.Case.Slug, new(), Token)).Items.Count(x =>
                x.Action == "consideration.screening-decided"
            )
        );
    }

    [Fact]
    public async Task ScreeningDecision_IndependentAuthorityAndSourceGuards_RejectsUnauthorizedArchivedOrStaleWrites()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var decisions = scope.GetRequiredService<IScreeningDecisions>();
        var basis = await decisions.GetAsync(data.Case.Slug, Token);
        Assert.False(basis.HasSavedBrief);
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            decisions.RecordAsync(
                data.Case.Slug,
                Request(basis, ScreeningOutcome.ProceedToInterview),
                Token
            )
        );
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Decide, true, 0),
            Token
        );
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            decisions.RecordAsync(
                data.Case.Slug,
                Request(basis, ScreeningOutcome.ProceedToInterview) with
                {
                    ExpectedBasisVersion = new('f', 64),
                },
                Token
            )
        );
        var cases = scope.GetRequiredService<IConsiderationsService>();
        var archived = await cases.SetArchivedAsync(
            data.Case.Slug,
            new(true, basis.Version),
            Token
        );
        var archivedReview = await decisions.GetAsync(data.Case.Slug, Token);
        Assert.True(archivedReview.IsArchived);
        await Assert.ThrowsAsync<HiringConflictException>(() =>
            decisions.RecordAsync(
                data.Case.Slug,
                Request(archivedReview, ScreeningOutcome.ProceedToInterview),
                Token
            )
        );
        Assert.DoesNotContain(
            (await cases.GetHistoryAsync(data.Case.Slug, new(), Token)).Items,
            x => x.Action == "consideration.screening-decided"
        );
        var foreign = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var other = fixture.Services(foreign.Owner, foreign.Organization);
        await Assert.ThrowsAsync<ConsiderationNotFoundException>(() =>
            other.GetRequiredService<IScreeningDecisions>().GetAsync(data.Case.Slug, Token)
        );
    }

    [Fact]
    public async Task ScreeningDecision_DecisionPermissionWithoutCaseOrSourceAccess_StillDeniesReadAndWrite()
    {
        var data = await new CandidateBriefTests(fixture).PrepareAsync();
        await using var scope = fixture.Services(data.Owner, data.Organization);
        var permissions = scope.GetRequiredService<IBusinessPermissions>();
        var decisions = scope.GetRequiredService<IScreeningDecisions>();
        var basis = await decisions.GetAsync(data.Case.Slug, Token);
        await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Decide, true, 0),
            Token
        );
        await permissions.ChangeAsync(
            data.Owner,
            new(OpeningPermissions.Maintain, false, 1),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            decisions.GetAsync(data.Case.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            decisions.RecordAsync(
                data.Case.Slug,
                Request(basis, ScreeningOutcome.ProceedToInterview),
                Token
            )
        );
        await permissions.ChangeAsync(
            data.Owner,
            new(ConsiderationPermissions.Maintain, false, 1),
            Token
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            decisions.GetAsync(data.Case.Slug, Token)
        );
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            decisions.RecordAsync(
                data.Case.Slug,
                Request(basis, ScreeningOutcome.ProceedToInterview),
                Token
            )
        );
    }
}
