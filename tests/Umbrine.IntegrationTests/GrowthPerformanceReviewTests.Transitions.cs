using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Theory]
    [InlineData(false, false, "growth.review.coverage-incomplete")]
    [InlineData(true, false, "growth.review.coverage-incomplete")]
    [InlineData(true, true, "growth.review.withdrawal-not-supported")]
    public async Task Unit_SelfAssessmentWithoutIndependentSupport_RejectsOfficialLevelDecision(
        bool withdraw,
        bool independentlyAssessed,
        string expectedCode
    )
    {
        var s = await SetupAsync();
        var review = await StartAsync(s, selfAssessment: true);
        var self = review.Participants.Single(x => x.IsSelfAssessment);
        var selfContent = Content(s, "Employee's own account");
        if (withdraw)
            selfContent = selfContent with
            {
                Skills =
                [
                    selfContent.Skills[0] with
                    {
                        Outcome = ReviewFindingOutcome.NotDemonstrated,
                        LevelKey = null,
                    },
                ],
            };

        review = await SaveAsync(s, s.Employee, review.Id, self.Id, selfContent);
        await SubmitAsync(s, s.Employee, review, self.Id);
        await AssessAsync(
            s,
            review.Id,
            independentlyAssessed
                ? Content(s, "Independent observation supports proficiency, not withdrawal")
                : new([], "No independent observation")
        );
        var decision = selfContent with
        {
            Skills =
            [
                selfContent.Skills[0] with
                {
                    LevelDecision = withdraw
                        ? ReviewLevelDecision.Withdraw
                        : ReviewLevelDecision.Confirm,
                },
            ],
        };
        var error = await Assert.ThrowsAsync<GrowthValidationException>(() =>
            CloseAsync(s, review.Id, decision)
        );
        Assert.Equal(expectedCode, error.Code);
        Assert.Equal(
            PerformanceReviewState.Consolidating,
            (await GetAsync(s, s.Hr, review.Id)).State
        );
        await using var scope = fixture.Services(s.Hr, s.Organization);
        Assert.Empty(
            await scope.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
    }

    [Fact]
    public async Task PerformanceReview_PartialPointResult_CannotConfirmOrWithdrawAFullLevel()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s, points: ["practice"]);
        await AssessAsync(s, review.Id, Content(s, "Selected requirement assessed"));
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            CloseAsync(
                s,
                review.Id,
                Content(s, "Full confirmation is outside this scope", ReviewLevelDecision.Confirm)
            )
        );
        review = await CloseAsync(s, review.Id, Content(s, "Point findings retained"));
        Assert.Equal(PerformanceReviewState.Closed, review.State);
        await using var scope = fixture.Services(s.Hr, s.Organization);
        Assert.Empty(
            await scope.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
    }

    [Fact]
    public async Task PerformanceReview_AllAssessorsAbstain_RequiresExplicitDeferralInsteadOfInventingCoverage()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, new([], "No observations available"));
        await Assert.ThrowsAsync<GrowthValidationException>(() =>
            CloseAsync(
                s,
                review.Id,
                Content(s, "No supporting observation", ReviewLevelDecision.Confirm)
            )
        );
        var deferred = new ReviewContributionContent(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.NotAssessed,
                    null,
                    "",
                    [],
                    "No practical evidence available; defer this requirement",
                    ReviewLevelDecision.Retain
                ),
            ],
            "Explicitly deferred"
        );
        review = await CloseAsync(s, review.Id, deferred);
        Assert.Equal(PerformanceReviewState.Closed, review.State);
    }

    [Fact]
    public async Task PerformanceReview_ReturnedParallelStage_RetainsDisclosedOriginalsButHidesNewPeerRevisions()
    {
        var s = await SetupAsync();
        var review = await StartAsync(s);
        await AssessAsync(s, review.Id, Content(s, "Previously disclosed original"));
        review = await GetAsync(s, s.Hr, review.Id);
        var first = review.Participants.Single(x => x.Person.UserId == s.First);
        var second = review.Participants.Single(x => x.Person.UserId == s.Second);
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            review = await hr.GetRequiredService<IPerformanceReviews>()
                .ReturnAsync(
                    review.Id,
                    new(
                        review.Version,
                        [first.Id, second.Id],
                        [s.Skill],
                        "Clarify both observations"
                    ),
                    Token
                );
        await SaveAsync(s, s.First, review.Id, first.Id, Content(s, "New-private-revision-248"));
        await SubmitAsync(s, s.First, await GetAsync(s, s.First, review.Id), first.Id);
        var stillIndependent = await GetAsync(s, s.Second, review.Id);
        Assert.Contains(
            stillIndependent.Contributions,
            x =>
                x.ParticipantId == first.Id
                && x.Content.OverallConclusion == "Previously disclosed original"
        );
        Assert.DoesNotContain(
            stillIndependent.Contributions,
            x =>
                x.ParticipantId == first.Id
                && x.Content.OverallConclusion == "New-private-revision-248"
        );
        await SaveAsync(s, s.Second, review.Id, second.Id, Content(s, "Second revised finding"));
        await SubmitAsync(s, s.Second, await GetAsync(s, s.Second, review.Id), second.Id);
        Assert.Contains(
            (await GetAsync(s, s.Second, review.Id)).Contributions,
            x =>
                x.ParticipantId == first.Id
                && x.Content.OverallConclusion == "New-private-revision-248"
        );
    }

    [Fact]
    public async Task PerformanceReview_AuditFailure_RollsBackClosureFeedbackReleaseAndLevelPublication()
    {
        var s = await SetupAsync();
        await using (var hr = fixture.Services(s.Hr, s.Organization))
            await hr.GetRequiredService<IExperiencePolicies>().ApplyAsync(new(0, 6, "Rate"), Token);
        await ExperienceAsync(s);
        var review = await StartAsync(s);
        review = await IncludeExperienceAsync(s, review.Id);
        await AssessAsync(s, review.Id, Content(s, "Private until approved"));
        await using (var scope = fixture.Services(s.Hr, s.Organization))
        {
            var service = scope.GetRequiredService<IPerformanceReviews>();
            review = await service.GetAsync(review.Id, Token);
            review = await service.SaveConsolidationAsync(
                review.Id,
                new(
                    review.Version,
                    review.Consolidation!.Version,
                    Content(s, "Explicit confirmation", ReviewLevelDecision.Confirm) with
                    {
                        Skills = Content(s, "Explicit confirmation", ReviewLevelDecision.Confirm)
                            .Skills.Select(finding =>
                                finding with
                                {
                                    ExperienceConfirmation = new(
                                        review
                                            .Sources.Where(source => source.Experience != null)
                                            .Select(source => source.Id)
                                            .ToArray()
                                    ),
                                }
                            )
                            .ToArray(),
                    }
                ),
                Token
            );
            review = await service.SubmitConsolidationAsync(
                review.Id,
                new(review.Version, review.Consolidation!.Version),
                Token
            );
        }

        await using var connection = new NpgsqlConnection(fixture.SetupConnectionString);
        await connection.OpenAsync(Token);
        await using var trigger = new NpgsqlCommand(
            """
            CREATE FUNCTION growth.reject_ppr_history() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'fixture history failure'; END; $$;
            CREATE TRIGGER reject_ppr_history BEFORE INSERT ON growth.history FOR EACH ROW EXECUTE FUNCTION growth.reject_ppr_history();
            """,
            connection
        );
        await trigger.ExecuteNonQueryAsync(Token);
        try
        {
            await using var scope = fixture.Services(s.Hr, s.Organization);
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                scope
                    .GetRequiredService<IPerformanceReviews>()
                    .DecideAsync(
                        review.Id,
                        new(review.Version, review.Consolidation!.Version, true, ""),
                        Token
                    )
            );
        }
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                "DROP TRIGGER reject_ppr_history ON growth.history; DROP FUNCTION growth.reject_ppr_history();",
                connection
            );
            await cleanup.ExecuteNonQueryAsync(CancellationToken.None);
        }

        await using (var employee = fixture.Services(s.Employee, s.Organization))
            Assert.Empty(
                (
                    await employee
                        .GetRequiredService<IPracticalExperience>()
                        .WorkspaceAsync(null, Token)
                ).Confirmed
            );
        var unchanged = await GetAsync(s, s.Employee, review.Id);
        Assert.Equal(PerformanceReviewState.AwaitingApproval, unchanged.State);
        Assert.Null(unchanged.Consolidation);
        Assert.Empty(unchanged.Contributions);
        await using var fresh = fixture.Services(s.Hr, s.Organization);
        Assert.Empty(
            await fresh.GetRequiredService<IConfirmedSkillLevels>().ListAsync(s.Person.Id, Token)
        );
    }

    [Fact]
    public async Task PerformanceReview_ConcurrentInitiationAndTenantRead_EnforceOneActiveReviewAndOrganizationIsolation()
    {
        var s = await SetupAsync();
        var first = await StartAsync(s);
        await Assert.ThrowsAsync<GrowthValidationException>(() => StartAsync(s));
        var foreign = await SetupAsync();
        await using var other = fixture.Services(foreign.Hr, foreign.Organization);
        await Assert.ThrowsAsync<GrowthNotFoundException>(() =>
            other.GetRequiredService<IPerformanceReviews>().GetAsync(first.Id, Token)
        );
        using var client = fixture.Client(s.HrSubject);
        using var refused = await client.PostAsJsonAsync(
            $"/api/organizations/{s.OrganizationSlug}/growth/performance-reviews/{first.Id}/cancel",
            new CancelPerformanceReview(first.Version, "Missing CSRF"),
            Token
        );
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
    }
}
