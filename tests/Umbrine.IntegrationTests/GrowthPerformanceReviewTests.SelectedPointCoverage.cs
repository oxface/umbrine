using Microsoft.Extensions.DependencyInjection;
using Umbrine.Growth.Contracts;

namespace Umbrine.IntegrationTests;

public sealed partial class GrowthPerformanceReviewTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Unit_SelectedPointCoverage_RequiresAssessmentOrExplicitDeferralForEverySelectedPoint(
        bool assessRemainingPoint
    )
    {
        var s = await SetupAsync();
        await using (var scope = fixture.Services(s.Hr, s.Organization))
        {
            var skills = scope.GetRequiredService<ISkills>();
            var skill = await skills.GetAsync(s.Skill, Token);
            skill = await skills.ReviseAsync(skill.Slug, skill.Version, Token);
            var content = skill.Draft!.Content;
            skill = await skills.SaveDraftAsync(
                skill.Slug,
                new(
                    content with
                    {
                        Levels =
                        [
                            content.Levels[0] with
                            {
                                Points =
                                [
                                    .. content.Levels[0].Points,
                                    new("theory", "Explain this ability", null),
                                ],
                            },
                        ],
                    },
                    skill.Version
                ),
                Token
            );
            await skills.PublishAsync(skill.Slug, skill.Version, Token);
        }

        var review = await StartAsync(s, points: ["practice", "theory"], revision: 2);
        var first = review.Participants.Single(x => x.Person.UserId == s.First);
        review = await SaveAsync(s, s.First, review.Id, first.Id, Content(s, "Practical finding"));
        await SubmitAsync(s, s.First, review, first.Id);

        review = await GetAsync(s, s.Second, review.Id);
        var second = review.Participants.Single(x => x.Person.UserId == s.Second);
        var secondContent = assessRemainingPoint
            ? Content(s, "Theoretical finding") with
            {
                Skills =
                [
                    Content(s, "Theoretical finding").Skills[0] with
                    {
                        AssessedPointKeys = ["theory"],
                    },
                ],
            }
            : new ReviewContributionContent([], "No additional observations");
        review = await SaveAsync(s, s.Second, review.Id, second.Id, secondContent);
        await SubmitAsync(s, s.Second, review, second.Id);

        var consolidated = Content(s, "Practical finding retained");
        if (!assessRemainingPoint)
        {
            var error = await Assert.ThrowsAsync<GrowthValidationException>(() =>
                CloseAsync(s, review.Id, consolidated)
            );
            Assert.Equal("growth.review.deferral-reason-required", error.Code);
            Assert.Equal(
                PerformanceReviewState.Consolidating,
                (await GetAsync(s, s.Hr, review.Id)).State
            );
            consolidated = consolidated with
            {
                Skills =
                [
                    consolidated.Skills[0] with
                    {
                        DeferralReason =
                            "Theory remains unassessed; no suitable evidence is available",
                    },
                ],
            };
        }

        review = await CloseAsync(s, review.Id, consolidated);
        Assert.Equal(PerformanceReviewState.Closed, review.State);
        Assert.Equal(
            ReviewLevelDecision.Retain,
            Assert.Single(review.Consolidation!.Content.Skills).LevelDecision
        );
    }
}
