using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Fact]
    public async Task Unit_HistoricalBaseline_IndependentConfirmation_ProjectsRecognizedStanding()
    {
        var s = await SetupAsync();
        await GrantBaselineConfirmationAsync(s);
        var source = await RecordHistoricalSourceAsync(s);
        Guid id;
        await using (var employee = fixture.Services(s.Employee, s.Organization))
        {
            var own = employee.GetRequiredService<IMyHistoricalBaselines>();
            id = (await own.RequestAsync(source.Slug, new("shared", source.Version), Token)).Id;
            await Assert.ThrowsAsync<GrowthConflictException>(() =>
                own.RequestAsync(source.Slug, new("shared", source.Version), Token)
            );
            var reviews = employee.GetRequiredService<IHistoricalBaselineReviews>();
            Assert.Empty((await reviews.ListAssignedAsync(new(), Token)).Items);
            await Assert.ThrowsAsync<GrowthNotFoundException>(() => reviews.GetAsync(id, Token));
        }

        await using (var unassigned = fixture.Services(s.First, s.Organization))
        {
            var reviews = unassigned.GetRequiredService<IHistoricalBaselineReviews>();
            Assert.Empty((await reviews.ListAssignedAsync(new(), Token)).Items);
            await Assert.ThrowsAsync<GrowthNotFoundException>(() => reviews.GetAsync(id, Token));
        }

        await using (var hr = fixture.Services(s.Hr, s.Organization))
        {
            var people = hr.GetRequiredService<IPeople>();
            Assert.Empty(await people.SkillLevelsAsync(s.Person.Slug, Token));
            var reviews = hr.GetRequiredService<IHistoricalBaselineReviews>();
            Assert.Equal(
                id,
                Assert.Single((await reviews.ListAssignedAsync(new(), Token)).Items).Id
            );
            var request = await reviews.GetAsync(id, Token);
            Assert.Equal("Original skill", request.Evidence.SkillName);
            Assert.Equal("Observed original practice", request.Evidence.Narrative);
            Assert.DoesNotContain("Private", System.Text.Json.JsonSerializer.Serialize(request));
            var rubric = Assert.Single(
                (await reviews.RubricsAsync(id, new(), "Ability", Token)).Items
            );
            Assert.Equal("basic", Assert.Single(rubric.Levels).Key);
            await Assert.ThrowsAsync<GrowthValidationException>(() =>
                reviews.ConfirmAsync(
                    id,
                    new(rubric.SkillSlug, rubric.Revision, "unknown", request.Version),
                    Token
                )
            );
            var confirmed = await reviews.ConfirmAsync(
                id,
                new(rubric.SkillSlug, rubric.Revision, "basic", request.Version),
                Token
            );
            Assert.Equal(HistoricalBaselineStatus.Confirmed, confirmed.Status);
            Assert.NotEmpty(confirmed.Mapping!.ConfirmedBy);

            var level = Assert.Single(await people.SkillLevelsAsync(s.Person.Slug, Token));
            Assert.Equal("Demonstrated", level.LevelLabel);
            Assert.Null(level.ReviewId);
            var provenance = Assert.IsType<PersonHistoricalSkillBaseline>(level.HistoricalBaseline);
            Assert.Equal(new DateOnly(2024, 3, 15), provenance.AssessedOn);
            Assert.Equal("External assessment", provenance.SourceName);
            Assert.Equal("Strong", provenance.OriginalRating);
            Assert.Equal(confirmed.Mapping.ConfirmedBy, provenance.ConfirmedBy);
        }

        var native = await StartAsync(s);
        await AssessAsync(s, native.Id, Content(s, "Demonstrated"));
        await CloseAsync(s, native.Id, Content(s, "Confirmed", ReviewLevelDecision.Confirm));
        Assert.Equal(native.Id, (await StandingAsync(s)).ReviewId);

        var withdrawal = await StartAsync(s);
        var failed = new ReviewContributionContent(
            [
                new(
                    s.Skill,
                    ReviewFindingOutcome.NotDemonstrated,
                    null,
                    "Practice ceased",
                    ["practice"],
                    "",
                    ReviewLevelDecision.Retain
                ),
            ],
            "The ability was tested and not demonstrated"
        );
        await AssessAsync(s, withdrawal.Id, failed);
        await CloseAsync(
            s,
            withdrawal.Id,
            failed with
            {
                Skills = [failed.Skills[0] with { LevelDecision = ReviewLevelDecision.Withdraw }],
            }
        );
        var standing = await StandingAsync(s);
        Assert.True(standing.IsWithdrawn);
        Assert.Equal(withdrawal.Id, standing.ReviewId);
    }

    [Fact]
    public async Task Unit_HistoricalBaseline_SourceCorrection_RequiresNewSharingAndPreservesConfirmation()
    {
        var s = await SetupAsync();
        await GrantBaselineConfirmationAsync(s);
        var source = await RecordHistoricalSourceAsync(s);
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var own = employee.GetRequiredService<IMyHistoricalBaselines>();
        var first = await own.RequestAsync(source.Slug, new("shared", source.Version), Token);
        var history = employee.GetRequiredService<IMyAssessmentHistory>();
        source = await history.CorrectAsync(
            source.Slug,
            new("Correct original source wording", source.Version),
            Token
        );
        Assert.Equal(
            HistoricalBaselineStatus.SourceChanged,
            Assert.Single(await own.ListOwnAsync(source.Slug, Token)).Status
        );

        await using (var hr = fixture.Services(s.Hr, s.Organization))
        {
            var reviews = hr.GetRequiredService<IHistoricalBaselineReviews>();
            Assert.Empty((await reviews.ListAssignedAsync(new(), Token)).Items);
            await Assert.ThrowsAsync<GrowthConflictException>(() =>
                reviews.ConfirmAsync(first.Id, new(s.Skill, 1, "basic", 1), Token)
            );
        }

        source = await history.RecordAsync(source.Slug, source.Version, Token);
        var replacement = await own.RequestAsync(source.Slug, new("shared", source.Version), Token);
        Assert.NotEqual(first.Id, replacement.Id);
        await using (var hr = fixture.Services(s.Hr, s.Organization))
        {
            var reviews = hr.GetRequiredService<IHistoricalBaselineReviews>();
            var pending = await reviews.GetAsync(replacement.Id, Token);
            await reviews.ConfirmAsync(
                replacement.Id,
                new(s.Skill, 1, "basic", pending.Version),
                Token
            );
        }

        await history.CorrectAsync(source.Slug, new("Amend private notes", source.Version), Token);
        Assert.Equal(
            HistoricalBaselineStatus.Confirmed,
            Assert.Single(await own.ListOwnAsync(source.Slug, Token)).Status
        );
        Assert.Equal("basic", (await StandingAsync(s)).LevelKey);
    }

    private async Task GrantBaselineConfirmationAsync(Setup s)
    {
        await using var admin = fixture.Services(s.Hr, s.Organization);
        var permissions = admin.GetRequiredService<IBusinessPermissions>();
        foreach (var user in new[] { s.Hr, s.Employee, s.First })
        {
            await permissions.ChangeAsync(
                user,
                new(HistoricalBaselinePermissions.Confirm, true, 0),
                Token
            );
        }
    }

    private async Task<HistoricalAssessmentDetail> RecordHistoricalSourceAsync(Setup s)
    {
        await using var employee = fixture.Services(s.Employee, s.Organization);
        var history = employee.GetRequiredService<IMyAssessmentHistory>();
        var source = await history.CreateAsync(Token);
        var skill = new HistoricalSkillResult(
            "shared",
            "Skills!B4",
            "Technical",
            "Original skill",
            "",
            "Strong",
            "External rubric",
            "Observed original practice",
            "",
            "",
            "",
            [],
            [],
            []
        );
        source = await history.SaveAsync(
            source.Slug,
            new(
                source.Content with
                {
                    Title = "Earlier external assessment",
                    AsOf = new DateOnly(2024, 3, 15),
                    SourceName = "External assessment",
                    SourceText = "Private original source",
                    Skills =
                    [
                        skill,
                        skill with
                        {
                            Key = "other",
                            SkillName = "Private unrelated skill",
                        },
                    ],
                },
                source.Version
            ),
            Token
        );
        return await history.RecordAsync(source.Slug, source.Version, Token);
    }
}
